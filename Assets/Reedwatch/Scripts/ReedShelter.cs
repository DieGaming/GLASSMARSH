using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ReedShelter : MonoBehaviour
{
    public Sprite completedSprite;
    public bool Built { get; private set; }

    public void Build()
    {
        GetComponent<SpriteRenderer>().sprite = completedSprite;
        Built = true;
    }
}
