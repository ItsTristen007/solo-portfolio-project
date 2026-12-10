using UnityEngine;
public class Background : MonoBehaviour
{
    public Camera cam;
    [Range(0f, 1f)] public float parallaxX = 0.5f;
    [Range(0f, 1f)] public float parallaxY = 0.2f;

    Vector3 startPos, camStart;

    void Start()
    {
        if (cam == null) cam = Camera.main;
        startPos = transform.position;
        camStart = cam.transform.position;
    }

    void LateUpdate()
    {
        Vector3 delta = cam.transform.position - camStart;
        transform.position = new Vector3(startPos.x + delta.x * parallaxX, startPos.y + delta.y * parallaxY, startPos.z);
    }
}