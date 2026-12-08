using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

public enum MovementMode
{
    Walk = 0,
    HighSpeed = 1,
    KnownTeleport = 2,
    RandomTeleport = 3
}

public class MovementModeController : MonoBehaviour
{
    [Header("Referanslar")]
    public ThirdPersonController thirdPersonController;
    public CharacterController characterController;

    [Header("Hız Ayarları (m/sn)")]
    public float normalWalkSpeed = 2.0f;
    public float normalSprintSpeed = 5.335f;
    public float highSpeedWalk = 18.0f;
    public float highSpeedSprint = 28.0f;

    [Header("Harita Sınırları (15x15 = 750m)")]
    public float mapMinX = 25f;
    public float mapMaxX = 725f;
    public float mapMinZ = 25f;
    public float mapMaxZ = 725f;
    public float safeSpawnHeight = 40f;

    [Header("Tuş Atamaları (New Input System)")]
    public Key toggleHighSpeedKey = Key.H;
    public Key randomTeleportKey = Key.R;

    public MovementMode CurrentMode { get; private set; } = MovementMode.Walk;

    private bool isHighSpeed = false;
    private float teleportFlagTimer = 0f;

    void Start()
    {
        if (thirdPersonController == null)
            thirdPersonController = GetComponent<ThirdPersonController>();
        if (characterController == null)
            characterController = GetComponent<CharacterController>();

        ApplySpeedSettings();
    }

    void Update()
    {
        if (Keyboard.current != null)
        {
            // 1. High Speed Toggle (H)
            if (Keyboard.current[toggleHighSpeedKey].wasPressedThisFrame)
            {
                isHighSpeed = !isHighSpeed;
                ApplySpeedSettings();
                Debug.Log($"Hareket Modu: {(isHighSpeed ? "Yüksek Hız" : "Normal Yürüyüş")}");
            }

            // 2. Random Teleport (R)
            if (Keyboard.current[randomTeleportKey].wasPressedThisFrame)
            {
                TriggerRandomTeleport();
            }
        }

        if (teleportFlagTimer > 0f)
        {
            teleportFlagTimer -= Time.deltaTime;
            if (teleportFlagTimer <= 0f)
            {
                CurrentMode = isHighSpeed ? MovementMode.HighSpeed : MovementMode.Walk;
            }
        }
    }

    private void ApplySpeedSettings()
    {
        if (thirdPersonController == null) return;

        thirdPersonController.MoveSpeed = isHighSpeed ? highSpeedWalk : normalWalkSpeed;
        thirdPersonController.SprintSpeed = isHighSpeed ? highSpeedSprint : normalSprintSpeed;

        if (teleportFlagTimer <= 0f)
        {
            CurrentMode = isHighSpeed ? MovementMode.HighSpeed : MovementMode.Walk;
        }
    }

    public void TriggerRandomTeleport()
    {
        float randX = Random.Range(mapMinX, mapMaxX);
        float randZ = Random.Range(mapMinZ, mapMaxZ);
        Vector3 targetPos = new Vector3(randX, safeSpawnHeight, randZ);

        TeleportTo(targetPos, isKnownTarget: false);
    }

    public void TeleportTo(Vector3 targetPosition, bool isKnownTarget)
    {
        if (Physics.Raycast(new Vector3(targetPosition.x, 200f, targetPosition.z), Vector3.down, out RaycastHit hit, 300f))
        {
            targetPosition.y = hit.point.y + 1.5f;
        }

        if (characterController != null) characterController.enabled = false;
        transform.position = targetPosition;
        if (characterController != null) characterController.enabled = true;

        CurrentMode = isKnownTarget ? MovementMode.KnownTeleport : MovementMode.RandomTeleport;
        teleportFlagTimer = 0.25f;

        Debug.Log($"Işınlanma Gerçekleşti ({CurrentMode}) -> {targetPosition}");
    }
}