using UnityEngine;

public class TeleportPortal : MonoBehaviour
{
    [Header("Hedef Ayarı")]
    public Vector3 targetWorldPosition; // Işınlanılacak sabit koordinat
    public float cooldown = 2.0f;       // Çift ışınlanmayı önlemek için bekleme

    private float lastUseTime = -10f;

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time - lastUseTime < cooldown) return;

        MovementModeController controller = other.GetComponent<MovementModeController>();
        if (controller != null)
        {
            lastUseTime = Time.time;
            controller.TeleportTo(targetWorldPosition, isKnownTarget: true);
        }
    }
}