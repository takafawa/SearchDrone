using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

[RequireComponent(typeof(Rigidbody))]
public class DroneAgent : Agent
{
    [Header("Motor Transforms")]
    public Transform motorFront;
    public Transform motorBack;
    public Transform motorLeft;
    public Transform motorRight;

    [Header("Target")]
    public Transform target;

    [Header("Flight Physics")]
    public float maxThrottle = 18f;

    private Rigidbody rb;
    private Vector3 startWorldPosition;
    private Quaternion startWorldRotation;

    // Флаг: агент уже получил первое действие?
    private bool hasStarted = false;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = Vector3.zero;
        rb.angularDamping = 15f;
        rb.linearDamping = 1f;

        startWorldPosition = transform.position;
        startWorldRotation = transform.rotation;

        hasStarted = false;
    }

    public override void OnEpisodeBegin()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        transform.position = startWorldPosition;
        transform.rotation = startWorldRotation;

        hasStarted = false;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        if (rb == null) return;

        sensor.AddObservation(transform.rotation);
        sensor.AddObservation(rb.linearVelocity);
        sensor.AddObservation(rb.angularVelocity);

        if (target != null)
        {
            Vector3 toTarget = target.position - transform.position;
            sensor.AddObservation(toTarget.normalized);
            sensor.AddObservation(toTarget.magnitude);
        }
        else
        {
            sensor.AddObservation(Vector3.zero);
            sensor.AddObservation(0f);
        }
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        hasStarted = true;

        float fForce = (actions.ContinuousActions[0] + 1f) * 0.5f * maxThrottle;
        float bForce = (actions.ContinuousActions[1] + 1f) * 0.5f * maxThrottle;
        float lForce = (actions.ContinuousActions[2] + 1f) * 0.5f * maxThrottle;
        float rForce = (actions.ContinuousActions[3] + 1f) * 0.5f * maxThrottle;

        ApplyMotorForce(motorFront, fForce);
        ApplyMotorForce(motorBack,  bForce);
        ApplyMotorForce(motorLeft,  lForce);
        ApplyMotorForce(motorRight, rForce);

        AddReward(0.001f);

        if (Vector3.Dot(transform.up, Vector3.up) < 0.3f)
        {
            AddReward(-0.5f);
            EndEpisode();
            return;
        }

        if (transform.position.y < 0.2f)
        {
            AddReward(-0.5f);
            EndEpisode();
            return;
        }

        if (target != null)
        {
            float distance = Vector3.Distance(transform.position, target.position);
            AddReward(0.01f / (distance + 1f));
        }
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var continuous = actionsOut.ContinuousActions;
        float throttle = Input.GetKey(KeyCode.Space) ? 1f : 0f;
        float pitch = 0f, roll = 0f, yaw = 0f;

        if (Input.GetKey(KeyCode.W)) pitch = 1f;
        if (Input.GetKey(KeyCode.S)) pitch = -1f;
        if (Input.GetKey(KeyCode.A)) roll = 1f;
        if (Input.GetKey(KeyCode.D)) roll = -1f;

        if (Input.GetKey(KeyCode.E)) yaw = 1f;
        if (Input.GetKey(KeyCode.Q)) yaw = -1f;

        float baseForce = throttle;
        continuous[0] = Mathf.Clamp(baseForce - pitch + yaw, -1f, 1f);
        continuous[1] = Mathf.Clamp(baseForce + pitch + yaw, -1f, 1f);
        continuous[2] = Mathf.Clamp(baseForce - roll - yaw, -1f, 1f);
        continuous[3] = Mathf.Clamp(baseForce + roll - yaw, -1f, 1f);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!hasStarted || rb == null || !this.enabled) return;
        if (collision.gameObject.CompareTag("Obstacle"))
        {
            AddReward(-1f);
            EndEpisode();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!hasStarted || rb == null || !this.enabled) return;
        if (other.CompareTag("Victim"))
        {
            AddReward(5f);
            EndEpisode();
        }
    }

    private void ApplyMotorForce(Transform motor, float force)
    {
        if (motor == null || rb == null) return;
        float finalForce = Mathf.Max(0f, force);
        rb.AddForceAtPosition(motor.up * finalForce, motor.position, ForceMode.Force);
    }
}