using UnityEngine;

public class MouseFollowCamera : MonoBehaviour
{
    [SerializeField] private Vector2 maxOffset = new Vector2(2f, 1.5f);
    [SerializeField] private float smoothSpeed = 5f;

    private Vector3 startPos;

    private void Start()
    {
        startPos = transform.position;
    }

    private void LateUpdate()
    {
        float normX = (Input.mousePosition.x / Screen.width) * 2f - 1f;
        float normY = (Input.mousePosition.y / Screen.height) * 2f - 1f;

        normX = Mathf.Clamp(normX, -1f, 1f);
        normY = Mathf.Clamp(normY, -1f, 1f);

        Vector3 targetPos = new Vector3(
            startPos.x + normX * maxOffset.x,
            startPos.y + normY * maxOffset.y,
            startPos.z
        );

        transform.position = Vector3.Lerp(transform.position, targetPos, smoothSpeed * Time.deltaTime);
    }
}
