using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Mouse")]
    public float mouseSensitivity = 0.12f;
    public float minPitch = -25f;
    public float maxPitch = 60f;
    public bool invertY = false;

    [Header("Camera Position")]
    public bool firstPerson = true;
    public float distance = 5f;
    public float targetHeight = 1.65f;
    public float cameraHeight = 1.2f;

    [Header("Camera Response")]
    public float positionSharpness = 20f;
    public float rotationSharpness = 25f;

    private float yaw;
    private float pitch;

    void Start()
    {
        // If Target is empty, use the camera's parent as the player.
        if (target == null && transform.parent != null)
            target = transform.parent;

        if (target == null)
        {
            Debug.LogError(
                "PlayerCamera: Assign the Player transform to Target."
            );
            enabled = false;
            return;
        }

        yaw = target.eulerAngles.y;

        Vector3 angles = transform.eulerAngles;
        pitch = angles.x > 180f ? angles.x - 360f : angles.x;

        if (!firstPerson)
            pitch = 15f;

        pitch = ClampPitch(pitch);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        UpdateCameraPosition(true);
    }

    void LateUpdate()
    {
        if (target == null || Time.timeScale <= 0f)
            return;

        ReadMouseInput();
        UpdateCameraPosition(false);
    }

    void ReadMouseInput()
    {
        if (Mouse.current == null)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        yaw += mouseDelta.x * mouseSensitivity;

        float verticalInput = mouseDelta.y * mouseSensitivity;
        pitch += invertY ? verticalInput : -verticalInput;
        pitch = ClampPitch(pitch);
    }

    float ClampPitch(float value)
    {
        float minimum = firstPerson ? -85f : minPitch;
        float maximum = firstPerson ? 85f : maxPitch;

        return Mathf.Clamp(value, minimum, maximum);
    }

    void UpdateCameraPosition(bool instant)
    {
        if (firstPerson)
        {
            transform.position =
                target.position + Vector3.up * targetHeight;

            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            return;
        }

        Vector3 lookTarget =
            target.position + Vector3.up * targetHeight;

        Quaternion cameraRotation =
            Quaternion.Euler(pitch, yaw, 0f);

        Vector3 offset = cameraRotation * new Vector3(
            0f,
            cameraHeight,
            -distance
        );

        Vector3 desiredPosition = lookTarget + offset;

        if (instant)
        {
            transform.position = desiredPosition;
            transform.rotation = cameraRotation;
            return;
        }

        float positionT = 1f - Mathf.Exp(
            -positionSharpness * Time.deltaTime
        );

        float rotationT = 1f - Mathf.Exp(
            -rotationSharpness * Time.deltaTime
        );

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            positionT
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            cameraRotation,
            rotationT
        );
    }

    public float GetYaw()
    {
        return yaw;
    }
}
