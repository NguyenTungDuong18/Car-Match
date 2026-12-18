using UnityEngine;

namespace CarMatch.Game
{
    // Tự căn camera nghiêng để thấy trọn bàn + bãi chờ với mọi tỉ lệ màn hình.
    // Vùng HUD phía trên được chừa bằng cách dịch phép chiếu (lens shift), không đổi góc nhìn.
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        Camera cam;
        Bounds bounds;
        float topReserve, bottomReserve;
        System.Func<float, float, float> extraTop;
        bool hasFit;
        int lastW, lastH;

        void Awake() { cam = GetComponent<Camera>(); }

        // top/bottom tính theo đơn vị Canvas (tham chiếu 1080x1920, match 0.5).
        // extraTop(canvasW, canvasH) = chỗ chừa thêm ở trên theo cỡ Canvas hiện tại (tính lại mỗi lần đổi cỡ cửa sổ), vd. bảng tiêu chí sao nằm dưới HUD/hộp hướng dẫn khi cửa sổ hẹp.
        public void Fit(Bounds b, float top, float bottom, System.Func<float, float, float> extraTop = null)
        {
            if (cam == null) cam = GetComponent<Camera>();
            bounds = b; topReserve = top; bottomReserve = bottom; this.extraTop = extraTop; hasFit = true;
            Apply();
        }

        void LateUpdate()
        {
            if (hasFit && (cam.pixelWidth != lastW || cam.pixelHeight != lastH)) Apply();
        }

        void Apply()
        {
            lastW = cam.pixelWidth; lastH = cam.pixelHeight;
            if (lastW <= 0 || lastH <= 0) return;
            float aspect = (float)lastW / lastH;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = config.backgroundColor;
            cam.fieldOfView = config.cameraFov;

            // Chiều cao Canvas với CanvasScaler 1080x1920 match 0.5 = sqrt(1080*1920/aspect).
            float canvasH = Mathf.Sqrt(1080f * 1920f / aspect);
            float lo = -1f + 2f * bottomReserve / canvasH;
            float hi = 1f - 2f * (topReserve + (extraTop != null ? extraTop(canvasH * aspect, canvasH) : 0f)) / canvasH;
            if (hi - lo < 0.4f) hi = lo + 0.4f;

            var rot = Quaternion.Euler(config.cameraPitch, 0f, 0f);
            var inv = Quaternion.Inverse(rot);
            float tanV = Mathf.Tan(config.cameraFov * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * aspect * 0.97f;
            float halfH = (hi - lo) * 0.5f * tanV;

            var c = bounds.center; var e = bounds.extents;
            float d = 0f;
            for (int i = 0; i < 8; i++)
            {
                var q = inv * new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                d = Mathf.Max(d, Mathf.Abs(q.x) / tanH - q.z, Mathf.Abs(q.y) / halfH - q.z);
            }
            transform.SetPositionAndRotation(c - rot * Vector3.forward * d, rot);

            var m = Matrix4x4.Perspective(config.cameraFov, aspect, 0.3f, 200f);
            m[1, 2] = -(lo + hi) * 0.5f;   // dịch ảnh để bàn nằm giữa vùng còn trống
            cam.projectionMatrix = m;

            // Căn lại: dịch thêm để khối nội dung nằm đúng giữa vùng trống (phối cảnh làm lệch tâm).
            float ymin = 2f, ymax = -2f;
            for (int i = 0; i < 8; i++)
            {
                var p = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                float y = cam.WorldToViewportPoint(p).y * 2f - 1f;
                ymin = Mathf.Min(ymin, y); ymax = Mathf.Max(ymax, y);
            }
            m[1, 2] -= (lo + hi) * 0.5f - (ymin + ymax) * 0.5f;
            cam.projectionMatrix = m;
        }
    }
}
