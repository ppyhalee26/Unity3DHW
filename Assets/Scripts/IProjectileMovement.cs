using UnityEngine;

public interface IProjectileMovement
{
    void Begin(Rigidbody body);
    void Step(Rigidbody body, float deltaTime);
    void End(Rigidbody body);
}
