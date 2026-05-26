using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class DronePlusFinalController : MonoBehaviour
{
    [Header("Motor Transforms")]
    public Transform motorFront;
    public Transform motorBack;
    public Transform motorLeft;
    public Transform motorRight;

    [Header("Flight Physics")]
    public float throttlePower = 11f;
    public float stabilityGain = 0.5f;
    public float dampingGain = 2f;

    [Header("Movement Settings")]
    public float tiltSensitivity = 2f;
    public float yawSensitivity = 1.5f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = Vector3.zero;
        rb.angularDamping = 15f;
        rb.linearDamping = 1f;
    }

    void FixedUpdate()
    {
        if (!IsConfigured()) return;

        // --- Сбор ввода ---
        float throttle = Input.GetKey(KeyCode.Space) ? 1f : 0f;
        float pitchInput = Input.GetAxis("Vertical");   // W (+1), S (-1)
        float rollInput  = Input.GetAxis("Horizontal"); // D (+1), A (-1)

        // Инвертируем крен, чтобы A = влево, D = вправо
        rollInput *= -1f;   // <-- вот это исправление

        float yawInput = 0f;
        if (Input.GetKey(KeyCode.Q)) yawInput = -1f;
        if (Input.GetKey(KeyCode.E)) yawInput =  1f;

        // --- Стабилизация ---
        float currentPitch = Mathf.DeltaAngle(0, transform.eulerAngles.x);
        float currentRoll  = Mathf.DeltaAngle(0, transform.eulerAngles.z);
        Vector3 localAngularVel = transform.InverseTransformDirection(rb.angularVelocity);

        float pitchStab = (currentPitch * stabilityGain) + (localAngularVel.x * dampingGain);
        float rollStab  = (currentRoll  * stabilityGain) + (localAngularVel.z * dampingGain);

        pitchStab = Mathf.Clamp(pitchStab, -6f, 6f);
        rollStab  = Mathf.Clamp(rollStab,  -6f, 6f);

        // --- Распределение сил ---
        float baseForce = throttle * throttlePower;

        // Тангаж (перед/зад)
        float fForce = baseForce - (pitchInput * tiltSensitivity) + pitchStab;
        float bForce = baseForce + (pitchInput * tiltSensitivity) - pitchStab;

        // Крен (лево/право) – теперь A уменьшает левый мотор, D уменьшает правый
        float lForce = baseForce - (rollInput * tiltSensitivity) + rollStab;
        float rForce = baseForce + (rollInput * tiltSensitivity) - rollStab;

        ApplyMotorForce(motorFront, fForce);
        ApplyMotorForce(motorBack,  bForce);
        ApplyMotorForce(motorLeft,  lForce);
        ApplyMotorForce(motorRight, rForce);

        // --- Рысканье (Yaw) ---
        float currentYawSpeed = localAngularVel.y;
        float yawTorque = (yawInput * yawSensitivity) - (currentYawSpeed * 2f);
        rb.AddRelativeTorque(0f, yawTorque, 0f, ForceMode.Force);
    }

    void ApplyMotorForce(Transform t, float force)
    {
        float finalForce = Mathf.Max(0, force);
        rb.AddForceAtPosition(t.up * finalForce, t.position, ForceMode.Force);
    }

    bool IsConfigured()
    {
        if (motorFront && motorBack && motorLeft && motorRight) return true;
        Debug.LogWarning("Drone: Не все моторы назначены в Инспекторе!");
        return false;
    }
}