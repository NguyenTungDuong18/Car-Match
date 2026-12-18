using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CarMatch.Core;

namespace CarMatch.Game
{
    // View + hoạt ảnh của một xe. Logic KHÔNG nằm ở đây (GameState quyết định, controller ra lệnh).
    // Rời bàn xe chạy trên mặt đất theo đường vòng tới ô bãi chờ (Driving); tới nơi thì "đuổi theo" BankTarget
    // bằng SmoothDamp (Parked) nên chạm nhanh liên tục không bao giờ lệch ô.
    public class CarView : MonoBehaviour
    {
        public enum Mode { OnBoard, Driving, Parked }

        public Car Car { get; private set; }
        public int Id => Car.Id;
        public Mode CurrentMode { get; private set; }
        public bool OnBoard => CurrentMode == Mode.OnBoard;
        public bool BlockedBusy { get; private set; }
        public bool Shaking { get; private set; }
        public bool Popping { get; private set; }
        public bool HasArrived { get; private set; }     // đã tới ô bãi ít nhất 1 lần
        public bool PendingMatch;                        // đang chờ nổ cùng 2 xe khác
        public Vector3 BankTarget;                       // controller cập nhật mỗi khi thứ tự bãi đổi

        // Một đoạn của lộ trình: thẳng (a, dir) hoặc cung tròn (tâm c, bán kính r, bắt đầu từ c+e0 theo hướng dir).
        struct Piece { public bool arc; public Vector3 a, dir, c, e0; public float r, start, len; }

        GameConfig cfg;
        BoardView board;
        Transform tilt;                                  // child "Model": nghiêng/ngóc áp lên đây, không lên transform gốc
        Vector3 homePos, moveOffset, shakeOffset, basePos, vel, routeTarget, off;
        Quaternion homeRot;
        float runSpeed, dist = 99f, scaleCur = 1f, popT, u, routeLen, finalStartU, firstCap;
        float yaw, yawRate, pitch, roll, driveT, smokeT, dustT, parkT;
        readonly List<Vector3> fixedPts = new List<Vector3>(), pts = new List<Vector3>();
        readonly List<Piece> pieces = new List<Piece>();
        Action popDone;
        Coroutine shakeRoutine;
        BoxCollider box;
        GameObject noseArrow;

        // Bãi chờ: đứng yên tại ô (sai số nhỏ).
        public bool Settled => CurrentMode == Mode.Parked && dist < 0.03f && vel.sqrMagnitude < 0.04f;
        public bool Busy => BlockedBusy || Shaking || Popping || CurrentMode == Mode.Driving
                            || (CurrentMode == Mode.Parked && !Settled);

        public static CarView Create(Car car, BoardView board, GameConfig cfg, MaterialCache mats, Transform parent)
        {
            var go = new GameObject("Car_" + car.Id);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<CarView>();
            v.Build(car, board, cfg, mats);
            return v;
        }

        void Build(Car car, BoardView b, GameConfig c, MaterialCache m)
        {
            Car = car; cfg = c; board = b;
            float cs = cfg.cellSize;
            homePos = (board.CellToWorld(car.Tail) + board.CellToWorld(car.Nose)) * 0.5f;
            homeRot = Quaternion.Euler(0f, BoardView.YawOf(car.Dir), 0f);
            transform.SetPositionAndRotation(homePos, homeRot);

            float y0 = cfg.tileHeight;
            var model = LoadModel(car.Length);
            if (model != null) { BuildModel(model, m, y0); tilt = transform.Find("Model"); }
            else
            {
                Debug.LogWarning("[CarView] Thiếu model Resources/Models/" + (car.Length <= 2 ? "Car" : "Bus") + " -> dùng hộp dự phòng.");
                BuildPrimitive(m, y0);
            }

            // Collider phủ cả ô (kể cả khe) để chạm bằng ngón tay dễ trúng.
            box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, y0 + 0.4f, 0);
            box.size = new Vector3(cs * 0.98f, 0.8f, car.Length * cs * 0.98f);
            Renderers = GetComponentsInChildren<Renderer>();   // lưu 1 lần: GameController.CarScreenRect hỏi mỗi frame khi hướng dẫn
        }

        public Renderer[] Renderers { get; private set; }

        static GameObject carModel, busModel;

        // Xe 1-2 ô dùng Car.fbx, xe >= 3 ô dùng Bus.fbx (đầu xe = +Z cục bộ, đã kiểm trong Unity, không cần xoay bù).
        static GameObject LoadModel(int length)
        {
            if (length <= 2) return carModel != null ? carModel : (carModel = Resources.Load<GameObject>("Models/Car"));
            return busModel != null ? busModel : (busModel = Resources.Load<GameObject>("Models/Bus"));
        }

        void BuildModel(GameObject prefab, MaterialCache mats, float y0)
        {
            bool bus = Car.Length >= 3;
            float cs = cfg.cellSize, fitL = Car.Length * cs - cfg.carLengthGap;
            float modelL = bus ? 2.8f : 1.8f;
            // Xe hơi/buýt 3 ô: thu phóng đều theo ô; xe >= 4 ô kéo giãn riêng trục Z; xe 1 ô thu nhỏ đều cho vừa ô.
            float u = Mathf.Min(cs, fitL / modelL);
            var scale = new Vector3(u, u, Car.Length >= 4 ? fitL / modelL : u);
            var m = Instantiate(prefab, transform);
            m.name = "Model";
            m.transform.localPosition = new Vector3(0f, y0, 0f);
            m.transform.localRotation = Quaternion.identity;
            m.transform.localScale = scale;
            // Unity xáo thứ tự slot khi import nên tìm slot Body theo tên; các slot khác dùng chung material của FBX.
            var body = mats.Get(cfg.GetColor(Car.Color));
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name.StartsWith("Body")) ms[i] = body;
                r.sharedMaterials = ms;
            }
            // Mũi tên sơn trên mặt đường ngay trước mũi xe (lộ ra ngoài khe giữa 2 ô): chỉ rõ đầu xe, ẩn khi xe rời bàn.
            var ind = new GameObject("NoseArrow").transform;
            ind.SetParent(transform, false);
            float tip = fitL / 2 + 0.2f * cs, arm = 0.3f * cs;
            var mat = mats.Get(cfg.headlightColor);
            for (int s = -1; s <= 1; s += 2)
                Prim.Cube(ind, "Arm", new Vector3(s * arm * 0.38f, y0 + 0.01f, tip - arm * 0.32f), new Vector3(0.07f, 0.02f, arm), mat)
                    .localRotation = Quaternion.Euler(0f, -s * 50f, 0f);
            noseArrow = ind.gameObject;
        }

        // Hộp dự phòng khi không nạp được model.
        void BuildPrimitive(MaterialCache mats, float y0)
        {
            float cs = cfg.cellSize;
            float bodyL = Car.Length * cs - cfg.carLengthGap, bodyW = cs * cfg.carWidthRatio;
            Prim.Cube(transform, "Body", new Vector3(0, y0 + cfg.carHeight / 2, 0),
                new Vector3(bodyW, cfg.carHeight, bodyL), mats.Get(cfg.GetColor(Car.Color)));
            // Cabin lệch về phía mũi (+z cục bộ) để nhìn ra hướng xe ngay.
            float cabL = Mathf.Min(bodyL * 0.38f, cs * 0.8f);
            Prim.Cube(transform, "Cabin", new Vector3(0, y0 + cfg.carHeight + cfg.cabinHeight / 2, bodyL / 2 - cabL / 2 - bodyL * 0.12f),
                new Vector3(bodyW * 0.7f, cfg.cabinHeight, cabL), mats.Get(cfg.cabinColor));
            for (int s = -1; s <= 1; s += 2)
                Prim.Cube(transform, "Light", new Vector3(s * bodyW * 0.3f, y0 + cfg.carHeight * 0.55f, bodyL / 2),
                    new Vector3(0.14f, 0.12f, 0.06f), mats.Get(cfg.headlightColor));
        }

        // ---------- lệnh từ controller ----------

        // Rời bàn: dựng lộ trình mặt đất (thẳng ra làn đường vòng -> vòng xuống đường trước -> lái vào ô).
        public void StartExit()
        {
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);
            shakeOffset = moveOffset = Vector3.zero; Shaking = false;
            box.enabled = false;
            if (noseArrow != null) noseArrow.SetActive(false);
            basePos = transform.position;
            BuildFixedRoute();
            routeTarget = BankTarget;
            BuildPieces();
            u = 0f; off = Vector3.zero; driveT = 0f; smokeT = 0f; dustT = 0f;
            runSpeed = cfg.exitStartSpeed;
            yaw = transform.eulerAngles.y;
            CurrentMode = Mode.Driving;
            var fwd = BoardView.DirToWorld(Car.Dir);
            for (int i = 0; i < cfg.launchDustCount; i++)   // cụm bụi sau đuôi lúc vọt
                Puff(basePos - fwd * (HalfLen() * (0.7f + 0.3f * i)) + Vector3.up * (cfg.tileHeight + 0.04f),
                    -fwd * 1f + Side(fwd) * UnityEngine.Random.Range(-1f, 1f) + Vector3.up * 0.1f, 0.34f, 0.5f, cfg.dustColor, 0f, 0.45f);
        }

        public void PlayBlocked(Vector3 dir, float travel, Action onHit) =>
            StartCoroutine(BlockedRoutine(dir, travel, onHit));

        public void PlayShake(Vector3 dir)
        {
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);
            shakeRoutine = StartCoroutine(ShakeRoutine(dir));
        }

        public void Pop(Action done)
        {
            Popping = true; popT = 0f; popDone = done;
        }

        // ---------- hoạt ảnh ----------

        IEnumerator BlockedRoutine(Vector3 dir, float travel, Action onHit)
        {
            BlockedBusy = true;
            float fwd = Mathf.Max(0.06f, travel / (cfg.blockedSpeed * cfg.cellSize));
            for (float t = 0; t < fwd; t += Time.deltaTime)
            {
                moveOffset = dir * (travel * Ease.InQuad(t / fwd));
                yield return null;
            }
            moveOffset = dir * travel;
            var hit = homePos + moveOffset + dir * (Car.Length * cfg.cellSize * 0.5f) + Vector3.up * 0.25f;
            for (int i = 0; i < cfg.sparkCount; i++)        // tia trắng bắn ra tại điểm va
                Puff(hit, new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), UnityEngine.Random.Range(0.8f, 2f), UnityEngine.Random.Range(-1.5f, 1.5f)) * 1.6f,
                    0.08f, 0.3f, Color.white, 8f);
            onHit?.Invoke();
            float a = cfg.blockedReturnDuration * 0.55f, b = cfg.blockedReturnDuration * 0.45f;
            float bounce = cfg.blockedBounceDistance * cfg.cellSize;
            for (float t = 0; t < a; t += Time.deltaTime)   // lùi vọt qua chỗ cũ
            {
                moveOffset = dir * Mathf.Lerp(travel, -bounce, Ease.OutCubic(t / a));
                yield return null;
            }
            for (float t = 0; t < b; t += Time.deltaTime)   // rồi về đúng chỗ
            {
                moveOffset = dir * Mathf.Lerp(-bounce, 0f, Ease.InOut(t / b));
                yield return null;
            }
            moveOffset = Vector3.zero;
            BlockedBusy = false;
        }

        IEnumerator ShakeRoutine(Vector3 dir)
        {
            Shaking = true;
            float T = cfg.blockerShakeDuration;
            for (float t = 0; t < T; t += Time.deltaTime)
            {
                float k = t / T;
                shakeOffset = dir * (cfg.blockerShakeAmount * Mathf.Sin(k * Mathf.PI * 6f) * (1 - k) * (1 - k));
                yield return null;
            }
            shakeOffset = Vector3.zero;
            Shaking = false;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            switch (CurrentMode)
            {
                case Mode.OnBoard:
                    transform.position = homePos + moveOffset + shakeOffset;
                    break;
                case Mode.Driving:
                    DriveStep(dt);
                    break;
                case Mode.Parked:
                    ParkedStep(dt);
                    break;
            }
            if (tilt != null) tilt.localRotation = Quaternion.Euler(pitch, 0f, roll);
            if (Popping) PopStep(dt);
        }

        // ---------- lộ trình mặt đất ----------

        static void AddPt(List<Vector3> l, Vector3 p)
        {
            p.y = 0f;
            if (l.Count == 0 || (l[l.Count - 1] - p).sqrMagnitude > 1e-6f) l.Add(p);
        }

        // Phần cố định của lộ trình (không đổi khi BankTarget đổi): từ xe ra tới đường trước. Chiều đi vòng chọn theo BankTarget lúc xuất phát.
        void BuildFixedRoute()
        {
            fixedPts.Clear();
            var s = basePos; var d = BoardView.DirToWorld(Car.Dir); var t = BankTarget;
            float L = board.RoadLeftX, R = board.RoadRightX, B = board.RoadBackZ, F = board.RoadFrontZ, V = board.ServiceLaneZ;
            bool left = (s.x - L) + (t.x - L) <= (R - s.x) + (R - t.x);
            float sx = left ? L : R;
            firstCap = cfg.turnRadius;
            AddPt(fixedPts, s);
            if (d.z > 0.5f)                     // Up: ra đường sau rồi vòng sang bên ngắn hơn
            {
                AddPt(fixedPts, new Vector3(s.x, 0f, B)); AddPt(fixedPts, new Vector3(sx, 0f, B));
            }
            else if (d.z < -0.5f)               // Down: bãi chờ chắn phía dưới nên rẽ ngang ở làn dịch vụ giữa bàn và bãi
            {
                firstCap = Mathf.Min(cfg.turnRadius, cfg.bankOffsetFromBoard * 0.5f);
                AddPt(fixedPts, new Vector3(s.x, 0f, V)); AddPt(fixedPts, new Vector3(sx, 0f, V));
            }
            else AddPt(fixedPts, new Vector3(d.x < 0f ? L : R, 0f, s.z));
            AddPt(fixedPts, new Vector3(fixedPts[fixedPts.Count - 1].x, 0f, F));
        }

        // Ghép phần cố định + chặng cuối theo BankTarget hiện tại rồi bo tròn các góc thành cung.
        void BuildPieces()
        {
            pts.Clear(); pts.AddRange(fixedPts);
            AddPt(pts, new Vector3(routeTarget.x, 0f, board.RoadFrontZ));
            AddPt(pts, routeTarget);
            pieces.Clear();
            float len = 0f, lastArc = 0f;
            var cur = pts[0];
            for (int i = 1; i < pts.Count; i++)
            {
                var dIn = pts[i] - pts[i - 1]; float lenIn = dIn.magnitude; dIn /= lenIn;
                float r = 0f, tl = 0f, phi = 0f; Vector3 dOut = Vector3.zero;
                if (i < pts.Count - 1)
                {
                    dOut = pts[i + 1] - pts[i]; float lenOut = dOut.magnitude; dOut /= lenOut;
                    phi = Mathf.Acos(Mathf.Clamp(Vector3.Dot(dIn, dOut), -1f, 1f));
                    if (phi > 0.01f && phi < 3f)
                    {
                        float tan = Mathf.Tan(phi * 0.5f);
                        r = Mathf.Min(i == 1 ? firstCap : cfg.turnRadius, 0.5f * lenIn / tan, 0.5f * lenOut / tan);
                        tl = r * tan;
                    }
                }
                float straight = (pts[i] - cur).magnitude - tl;
                if (straight > 1e-4f) { pieces.Add(new Piece { a = cur, dir = dIn, start = len, len = straight }); len += straight; }
                if (r > 0f)
                {
                    var t1 = pts[i] - dIn * tl;
                    var perp = (dOut - dIn * Vector3.Dot(dIn, dOut)).normalized;
                    pieces.Add(new Piece { arc = true, dir = dIn, c = t1 + perp * r, e0 = -perp * r, r = r, start = len, len = r * phi });
                    lastArc = len; len += r * phi;
                    cur = pts[i] + dOut * tl;
                }
                else cur = pts[i];
            }
            routeLen = len; finalStartU = lastArc;
        }

        // Vị trí + hướng chạy + có đang ở cung (cua) không, tại quãng đường uu dọc lộ trình.
        Vector3 Eval(float uu, out Vector3 h, out bool arc)
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                if (uu > p.start + p.len && i < pieces.Count - 1) continue;
                float s = Mathf.Clamp(uu - p.start, 0f, p.len);
                arc = p.arc;
                if (!p.arc) { h = p.dir; return p.a + p.dir * s; }
                float th = s / p.r, cs = Mathf.Cos(th), sn = Mathf.Sin(th);
                h = p.dir * cs - p.e0 / p.r * sn;
                return p.c + p.e0 * cs + p.dir * (p.r * sn);
            }
            h = Vector3.forward; arc = false; return basePos;
        }

        void DriveStep(float dt)
        {
            if (BankTarget != routeTarget)      // thứ tự bãi đổi giữa đường: dựng lại chặng cuối, bù lệch dần để không giật
            {
                var before = Eval(u, out _, out _);
                routeTarget = BankTarget; BuildPieces();
                u = Mathf.Min(u, routeLen);
                off += before - Eval(u, out _, out _);
            }
            driveT += dt;
            float cs = cfg.cellSize;
            runSpeed = Mathf.MoveTowards(runSpeed, cfg.roadSpeed, cfg.exitAcceleration * dt);
            // Giảm tốc mượt về parkSpeed khi tới ô: v = vEnd + sqrt(2*a*quãng còn lại).
            float sp = Mathf.Min(runSpeed * cs, cfg.parkSpeed * cs + Mathf.Sqrt(2f * cfg.parkDecel * cs * (routeLen - u)));
            Eval(u, out _, out bool inArc);
            if (inArc) sp = Mathf.Min(sp, cfg.cornerSpeed * cs);
            u = Mathf.Min(u + sp * dt, routeLen);
            var pos = Eval(u, out var h, out _);
            off *= Mathf.Exp(-12f * dt);
            basePos = pos + off;

            float ny = Mathf.LerpAngle(yaw, Mathf.Atan2(h.x, h.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-30f * dt));
            yawRate = dt > 1e-4f ? Mathf.DeltaAngle(yaw, ny) / dt : 0f;
            yaw = ny;
            transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yaw, 0f));

            float f = Mathf.Clamp01((u - finalStartU) / Mathf.Max(0.01f, routeLen - finalStartU));
            scaleCur = Mathf.Lerp(1f, cfg.bankCarScale, Ease.InOut(f));
            transform.localScale = Vector3.one * scaleCur;

            // Ngóc đầu lúc vọt; nghiêng thân ra phía ngoài khi vào cua.
            float k = 1f - Mathf.Exp(-14f * dt);
            pitch = Mathf.Lerp(pitch, driveT < cfg.launchPitchTime ? -cfg.launchPitch : 0f, k);
            roll = Mathf.Lerp(roll, cfg.maxRoll * Mathf.Clamp(yawRate / cfg.rollFullRate, -1f, 1f), k);

            var side = Side(h);
            if ((smokeT -= dt) <= 0f)
            {
                smokeT = cfg.smokeInterval;
                Puff(basePos - h * (HalfLen() + 0.05f) + Vector3.up * 0.18f,
                    -h * 0.4f + side * UnityEngine.Random.Range(-0.3f, 0.3f) + Vector3.up * 0.5f, cfg.smokeSize, cfg.smokeLife, cfg.smokeColor);
            }
            if (Mathf.Abs(yawRate) > 120f && (dustT -= dt) <= 0f)   // bụi ở bánh sau phía ngoài cua
            {
                dustT = 0.05f;
                Puff(basePos - h * (HalfLen() * 0.6f) - side * Mathf.Sign(yawRate) * 0.3f * scaleCur + Vector3.up * (cfg.tileHeight + 0.03f),
                    -side * Mathf.Sign(yawRate) * 0.6f + Vector3.up * 0.1f, 0.2f, 0.35f, cfg.dustColor, 0f, 0.45f);
            }

            if (u >= routeLen - 1e-4f) Arrive();
        }

        // Tới ô: phanh chúi đầu + nhún + vòng sáng màu xe trên mặt đường.
        void Arrive()
        {
            HasArrived = true;
            AudioManager.Play(Sfx.Park);
            CurrentMode = Mode.Parked;
            vel = Vector3.zero; parkT = 0f; pitch = cfg.parkPitch;
            dist = (BankTarget - basePos).magnitude;
            var c = cfg.GetColor(Car.Color);
            Fx.Ring(transform.parent, cfg.FxMat, BankTarget + Vector3.up * (cfg.tileHeight + 0.02f), Color.Lerp(c, Color.white, 0.3f),
                cfg.parkRingRadius, cfg.parkRingDuration, "ParkRing");
        }

        void ParkedStep(float dt)
        {
            basePos = Vector3.SmoothDamp(basePos, BankTarget, ref vel, cfg.bankShiftTime, cfg.bankMaxSpeed, dt);
            dist = (BankTarget - basePos).magnitude;
            float k = 1f - Mathf.Exp(-dt * 14f);
            scaleCur = Mathf.Lerp(scaleCur, cfg.bankCarScale, k);
            pitch = Mathf.Lerp(pitch, 0f, k); roll = Mathf.Lerp(roll, 0f, k);
            parkT += dt;
            float bounce = parkT < 0.25f ? cfg.parkBounce * Mathf.Sin(Mathf.PI * parkT / 0.25f) : 0f;
            transform.position = basePos;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.identity, 1f - Mathf.Exp(-dt * 10f));
            transform.localScale = Vector3.one * (scaleCur * (1f + bounce));
        }

        float HalfLen() => (Car.Length * cfg.cellSize - cfg.carLengthGap) * 0.5f * scaleCur;
        static Vector3 Side(Vector3 fwd) => new Vector3(fwd.z, 0f, -fwd.x);

        void Puff(Vector3 pos, Vector3 v, float size, float life, Color color, float gravity = 0f, float flat = 1f) =>
            Fx.Puff(transform.parent, cfg.FxMat, pos, v, size, life, color, cfg.fxMaxParticles, gravity, flat);

        void PopStep(float dt)
        {
            popT += dt / Mathf.Max(0.05f, cfg.matchPopDuration);
            float grow = 0.35f, s;
            if (popT < grow) s = Mathf.Lerp(1f, cfg.matchPopScale, Ease.OutCubic(popT / grow));
            else s = cfg.matchPopScale * (1f - Ease.InOut((popT - grow) / (1f - grow)));
            transform.localScale = Vector3.one * (scaleCur * Mathf.Max(0f, s));
            if (popT >= 1f)
            {
                Popping = false;
                var col = cfg.GetColor(Car.Color);
                PopBurst.Spawn(transform.parent, transform.position, cfg, col);
                Fx.Ring(transform.parent, cfg.FxMat, transform.position + Vector3.up * (cfg.tileHeight + 0.04f), Color.Lerp(col, Color.white, 0.25f),
                    cfg.matchWaveRadius, cfg.matchWaveDuration, "MatchWave");
                popDone?.Invoke();
                Destroy(gameObject);
            }
        }
    }
}
