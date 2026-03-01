using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AudioSource))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    public InputActionReference moveAction; // Player/Move

    [Header("Movement")]
    public float acceleration = 25f;
    public float maxSpeed = 18f;
    public float turnSpeed = 140f;

    [Header("Tuning")]
    public float lateralGrip = 8f;

    [Header("Audio")]
    public AudioClip engineSound;
    public float minPitch = 0.85f;
    public float maxPitch = 1.8f;
    public float minVolume = 0.25f;
    public float maxVolume = 0.9f;
    public float pitchSmooth = 10f;   // чем больше — тем быстрее меняется pitch
    public float volumeSmooth = 8f;

    Rigidbody rb;
    AudioSource source;
    Vector2 move;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();



        source = GetComponent<AudioSource>();
        source.clip = engineSound;
        source.loop = true;
        source.playOnAwake = false;

        // чтобы не было 3D-резонанса, если не надо:
        // source.spatialBlend = 1f; // 1 = 3D, 0 = 2D (выбери)
        // source.dopplerLevel = 0f; // часто лучше 0 для “движка”

        if (engineSound != null)
            source.Play();
    }

    void OnEnable()
    {
        if (moveAction != null)
        {
            moveAction.action.Enable();
            moveAction.action.performed += OnMove;
            moveAction.action.canceled += OnMove;
        }
    }

    void OnDisable()
    {
        if (moveAction != null)
        {
            moveAction.action.performed -= OnMove;
            moveAction.action.canceled -= OnMove;
            moveAction.action.Disable();
        }
    }

    void OnMove(InputAction.CallbackContext ctx)
    {
        move = ctx.ReadValue<Vector2>(); // x = рулёжка, y = газ/тормоз
    }

    void FixedUpdate()
    {
        // 1) Рулёжка
        float steer = move.x;
        if (Mathf.Abs(steer) > 0.001f)
        {
            float yaw = steer * turnSpeed * Time.fixedDeltaTime;
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, yaw, 0f));
        }

        // 2) Газ по forward
        float throttle = move.y;
        Vector3 forward = rb.rotation * Vector3.forward;

        float forwardSpeed = Vector3.Dot(rb.linearVelocity, forward);
        if (throttle > 0 && forwardSpeed < maxSpeed)
            rb.AddForce(forward * (throttle * acceleration), ForceMode.Acceleration);
        else if (throttle < 0)
            rb.AddForce(forward * (throttle * acceleration), ForceMode.Acceleration);

        // 3) Сцепление (гасим боковой снос)
        Vector3 right = rb.rotation * Vector3.right;
        float sideSpeed = Vector3.Dot(rb.linearVelocity, right);
        rb.AddForce(-right * (sideSpeed * lateralGrip), ForceMode.Acceleration);
    }

    void Update()
    {
        UpdateEngineAudio();
    }

    void UpdateEngineAudio()
    {
        if (source == null || source.clip == null) return;

        // скорость в диапазон 0..1
        float speed = rb.linearVelocity.magnitude;
        float tSpeed = Mathf.Clamp01(speed / maxSpeed);

        // газ: 0..1 (учтём только вперёд)
        float tThrottle = Mathf.Clamp01(move.y);

        // целевые значения
        float targetPitch = Mathf.Lerp(minPitch, maxPitch, tSpeed);

        // небольшой “подхват” по газу, чтобы звук реагировал на нажатие
        targetPitch *= Mathf.Lerp(0.98f, 1.05f, tThrottle);

        float targetVolume = Mathf.Lerp(minVolume, maxVolume, Mathf.Max(tSpeed, tThrottle));

        // сглаживание
        source.pitch = Mathf.Lerp(source.pitch, targetPitch, 1f - Mathf.Exp(-pitchSmooth * Time.deltaTime));
        source.volume = Mathf.Lerp(source.volume, targetVolume, 1f - Mathf.Exp(-volumeSmooth * Time.deltaTime));
    }

    
}