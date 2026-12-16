
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Range(0f, 1f)] private float smoothSpeed = 0.25f;
    [SerializeField, Min(0f)] private float deadZoneUp = 0.6f;
    [SerializeField, Min(0f)] private float deadZoneDown = 0;
    [SerializeField] private float leftBound = -44f;
    [SerializeField] private float rightBound = 66f;
    [SerializeField] private float topBound = 23f;
    [SerializeField] private float bottomBound = -7f;
    private Vector3 offset;
    private Camera cam;
    private const float ReferenceFrameRate = 60f;
    void Start()
    {
        cam = GetComponent<Camera>();
        offset = transform.position - target.position;
    }
    void LateUpdate()
    {
        Vector3 desiredPosition = target.position + offset;
        float t = CalculateSmoothFactor(smoothSpeed, Time.deltaTime);//计算平滑系数
        float deltaY = desiredPosition.y - transform.position.y;
        deltaY = ApplyVerticalDeadZone(deltaY, deadZoneUp, deadZoneDown);
        desiredPosition.y = transform.position.y + deltaY;//处理垂直死区
        desiredPosition = ClampToBounds(desiredPosition);//限制相机边界
        transform.position = Vector3.Lerp(transform.position, desiredPosition, t);
    }
    private static float CalculateSmoothFactor(float smoothSpeed, float deltaTime)
    {
        return 1f - Mathf.Pow(1f - smoothSpeed, deltaTime * ReferenceFrameRate);
    }
    private static float ApplyVerticalDeadZone(float deltaY, float deadZoneUp, float deadZoneDown)
    {
        if (deltaY > deadZoneUp)
        {
            return deltaY - deadZoneUp;
        }
        else if (deltaY < -deadZoneDown)
        {
            return deltaY + deadZoneDown;
        }
        else
        {
            return 0f;
        }
    }
    private Vector3 ClampToBounds(Vector3 position)
    {
        Vector2 halfSize = GetCameraHalfSize(cam);
        float minCameraX = leftBound + halfSize.x;
        float maxCameraX = rightBound - halfSize.x;
        float minCameraY = bottomBound + halfSize.y;
        float maxCameraY = topBound - halfSize.y;
        position.x = Mathf.Clamp(position.x, minCameraX, maxCameraX);
        position.y = Mathf.Clamp(position.y, minCameraY, maxCameraY);
        return position;
    }
    private static Vector2 GetCameraHalfSize(Camera camera)
    {
        float halfHeight = camera.orthographicSize;
        float halfWidth = halfHeight * camera.aspect;
        return new Vector2(halfWidth, halfHeight);
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 center = new Vector3((leftBound + rightBound) / 2f, (topBound + bottomBound) / 2f, 0f);
        Gizmos.DrawWireCube(center, new Vector3(rightBound - leftBound, topBound - bottomBound, 0f));//地图边界
        Camera viewCamera = GetComponent<Camera>();
        Vector2 cameraHalfSize = GetCameraHalfSize(viewCamera);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, new Vector3(rightBound - leftBound - cameraHalfSize.x * 2f, topBound - bottomBound - cameraHalfSize.y * 2f, 0f));//相机中心可移动范围
        if (!Application.isPlaying) return;
        Vector3 anchor = transform.position - offset;
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(new Vector3(anchor.x - 1f, anchor.y + deadZoneUp, anchor.z),
                        new Vector3(anchor.x + 1f, anchor.y + deadZoneUp, anchor.z));
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(anchor.x - 1f, anchor.y - deadZoneDown, anchor.z),
                        new Vector3(anchor.x + 1f, anchor.y - deadZoneDown, anchor.z));
    }
}
