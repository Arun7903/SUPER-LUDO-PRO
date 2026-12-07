using System.Collections;
using UnityEngine;

public class DiceRoller : MonoBehaviour
{
    [SerializeField] private float rollDuration = 1.0f;
    private bool rolling;
    public int LastValue { get; private set; }

    public void Roll()
    {
        if (!rolling) StartCoroutine(RollRoutine());
    }

    private IEnumerator RollRoutine()
    {
        rolling = true;
        float elapsed = 0f;
        Vector3 start = transform.eulerAngles;
        while (elapsed < rollDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / rollDuration);
            transform.Rotate(new Vector3(620f, 760f, 510f) * Time.deltaTime, Space.Self);
            transform.position = new Vector3(transform.position.x, 0.45f + Mathf.Sin(t * Mathf.PI) * 0.7f, transform.position.z);
            yield return null;
        }
        LastValue = Random.Range(1, 7);
        transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        transform.position = new Vector3(transform.position.x, 0.45f, transform.position.z);
        Debug.Log("SUPER LUDO PRO dice: " + LastValue);
        rolling = false;
    }

    private void OnMouseDown() { Roll(); }
}