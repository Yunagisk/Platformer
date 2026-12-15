using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField,Range(0f,1f)] private float smoothSpeed = 0.25f;
    [SerializeField, Min(0f)] private float deadZoneUp=0.6f;
    [SerializeField, Min(0f)] private float deadZoneDown=0;
    [SerializeField] private float leftBound=-44f;
    [SerializeField] private float rightBound=66f;
    [SerializeField] private float topBound=23f;
    [SerializeField] private float bottomBound=-7f;
    private Vector3 offset;
    private Camera cam;
    void Start()
    {
        cam=GetComponent<Camera>();
        offset = transform.position - target.position;
    }
    void LateUpdate()
    {
        Vector3 desiredPosition = target.position + offset;
        float t=1f-Mathf.Pow(1f-smoothSpeed, Time.deltaTime*60f);
        float deltaY = desiredPosition.y - transform.position.y;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float halfHeight = cam.orthographicSize;
        float minCameraX = leftBound + halfWidth;
        float maxCameraX = rightBound - halfWidth;
        float minCameraY = bottomBound + halfHeight;
        float maxCameraY = topBound - halfHeight;
        if(deltaY>deadZoneUp)
        {
            desiredPosition.y -= deadZoneUp;
        }else if(deltaY< -deadZoneDown)
        {
            desiredPosition.y += deadZoneDown;
        }else
        {
            desiredPosition.y = transform.position.y;
        }
        desiredPosition.x = Mathf.Clamp(desiredPosition.x, minCameraX, maxCameraX);
        desiredPosition.y = Mathf.Clamp(desiredPosition.y, minCameraY, maxCameraY);
        transform.position= Vector3.Lerp(transform.position, desiredPosition, t);
    }
    private void OnDrawGizmosSelected()
    {
        if(!Application.isPlaying) return;
        Vector3 anchor=transform.position - offset;
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(new Vector3(anchor.x-1f, anchor.y + deadZoneUp, anchor.z),
                        new Vector3(anchor.x + 1f, anchor.y + deadZoneUp, anchor.z));
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(anchor.x-1f, anchor.y - deadZoneDown, anchor.z), 
                        new Vector3(anchor.x + 1f, anchor.y - deadZoneDown, anchor.z));
    }
}
