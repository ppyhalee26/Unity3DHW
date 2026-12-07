using UnityEngine;

public sealed class LinearProjectileMovement : IProjectileMovement
{
    private readonly Vector3 velocity;
    public LinearProjectileMovement(Vector3 velocity) => this.velocity = velocity;
    public void Begin(Rigidbody body) => body.linearVelocity = velocity;
    public void Step(Rigidbody body, float deltaTime) { }
    public void End(Rigidbody body) { }
}
