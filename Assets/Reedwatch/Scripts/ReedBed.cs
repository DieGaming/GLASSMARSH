using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ReedBed : MonoBehaviour
{
    [SerializeField, Min(1)] float regrowSeconds = 5;
    float readyAt;
    public bool Ready => Time.time >= readyAt;

    public void Harvest()
    {
        readyAt = Time.time + regrowSeconds;
    }

    void Update() => GetComponent<SpriteRenderer>().color = Ready ? Color.white : new Color(.48f, .53f, .49f);
}
