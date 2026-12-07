using UnityEngine;

public sealed class OrbitProjectileMovement : IProjectileMovement
{
    readonly Transform center;
    readonly float radius, height, angularSpeed;
    float angle;
    public OrbitProjectileMovement(Transform center, float radius, float height, float angularSpeed, float angle)
    { this.center = center; this.radius = radius; this.height = height; this.angularSpeed = angularSpeed; this.angle = angle; }
    Vector3 Position => center.position + new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * radius, height, Mathf.Cos(angle * Mathf.Deg2Rad) * radius);
    public void Begin(Rigidbody body) { if (center) body.position = Position; body.linearVelocity = Vector3.zero; }
    public void Step(Rigidbody body, float deltaTime)
    {
        if (!center || deltaTime <= 0) { body.linearVelocity = Vector3.zero; return; }
        angle = (angle + angularSpeed * deltaTime) % 360;
        body.linearVelocity = (Position - body.position) / deltaTime;
    }
    public void End(Rigidbody body) { if (body) body.linearVelocity = Vector3.zero; }
}
