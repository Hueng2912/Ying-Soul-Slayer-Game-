using System;
using UnityEngine;

public class PlayerCrosshair : MonoBehaviour
{
    [Header("Crosshair")]
    public Camera viewCamera;
    public float checkDistance = 100f;
    public float size = 18f;
    public float thickness = 2f;
    public float gap = 4f;

    [Header("Colors")]
    public Color normalColor = Color.white;
    public Color enemyColor = Color.red;

    private bool aimingAtEnemy;

    void Awake()
    {
        if (viewCamera == null)
            viewCamera = Camera.main;
    }

    void Update()
    {
        aimingAtEnemy = false;

        if (viewCamera == null)
            return;

        Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            checkDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;

            if (hitTransform == transform || hitTransform.IsChildOf(transform))
                continue;

            aimingAtEnemy = hit.collider.GetComponentInParent<EnemyHealth>() != null;
            break;
        }
    }

    void OnGUI()
    {
        float centerX = Screen.width * 0.5f;
        float centerY = Screen.height * 0.5f;
        Color oldColor = GUI.color;
        GUI.color = aimingAtEnemy ? enemyColor : normalColor;

        GUI.DrawTexture(
            new Rect(centerX - thickness * 0.5f, centerY - size * 0.5f,
                thickness, size),
            Texture2D.whiteTexture
        );
        GUI.DrawTexture(
            new Rect(centerX - size * 0.5f, centerY - thickness * 0.5f,
                size, thickness),
            Texture2D.whiteTexture
        );

        GUI.color = Color.black;
        GUI.DrawTexture(
            new Rect(centerX - gap * 0.5f, centerY - gap * 0.5f, gap, gap),
            Texture2D.whiteTexture
        );

        GUI.color = oldColor;
    }
}
