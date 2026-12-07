using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer))]
public class ReedwatchKeeper : MonoBehaviour
{
    public float speed = 5;
    public void Move()
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        int direction = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0)
                      - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0);
        if (direction == 0) return;
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x + direction * speed * Time.deltaTime, -9.4f, 9.4f);
        transform.position = p;
        GetComponent<SpriteRenderer>().flipX = direction < 0;
    }
}
