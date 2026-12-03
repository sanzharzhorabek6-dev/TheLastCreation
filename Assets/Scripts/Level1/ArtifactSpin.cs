using UnityEngine;

// Медленное вращение рунного кольца вокруг оси Y.
public sealed class ArtifactSpin : MonoBehaviour
{
    public float speed = 30f;

    void Update()
    {
        transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.Self);
    }
}
