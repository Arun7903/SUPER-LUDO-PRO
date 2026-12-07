using UnityEngine;
using System.Collections;

public class LudoToken : MonoBehaviour
{
    public int playerIndex;
    public int tokenIndex;
    public int progress = -1; // -1 means yard; 0..51 track; 52..58 home lane
    public bool IsInYard => progress < 0;
    public bool IsFinished => progress >= LudoRules.TrackLength + LudoRules.HomeLength;

    public IEnumerator AnimateTo(Vector3 destination, float duration = 0.22f)
    {
        Vector3 start = transform.position;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float lift = Mathf.Sin(t * Mathf.PI) * 0.22f;
            transform.position = Vector3.Lerp(start, destination, t) + Vector3.up * lift;
            yield return null;
        }
        transform.position = destination;
    }

    public void ResetToYard(Vector3 yardPosition)
    {
        progress = -1;
        transform.position = yardPosition;
    }
}
