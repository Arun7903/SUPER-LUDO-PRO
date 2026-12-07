using System.Collections;
using UnityEngine;

public class TokenMover : MonoBehaviour
{
    [SerializeField] private float stepDistance = 0.7f;
    [SerializeField] private float stepDuration = 0.18f;
    private bool moving;

    public void MoveSteps(int steps)
    {
        if (!moving && steps > 0) StartCoroutine(MoveRoutine(steps));
    }

    private IEnumerator MoveRoutine(int steps)
    {
        moving = true;
        for (int i = 0; i < steps; i++)
        {
            Vector3 from = transform.position;
            Vector3 to = from + transform.forward * stepDistance;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / stepDuration;
                transform.position = Vector3.Lerp(from, to, Mathf.Clamp01(t));
                transform.position += Vector3.up * (Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.16f);
                yield return null;
            }
        }
        moving = false;
    }
}