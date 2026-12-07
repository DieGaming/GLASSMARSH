using UnityEngine;
using UnityEngine.InputSystem;

public class ReedwatchTide : MonoBehaviour
{
    public ReedwatchKeeper keeper;
    public ReedBed[] beds;
    public ReedShelter[] shelters;
    public SpriteRenderer landscape;
    [Min(1)] public int shelterCost = 3;
    [Min(1)] public float daySeconds = 35;
    int reeds, built, tide = 1;
    float clock;
    string prompt = "";
    string ending;

    void Update()
    {
        if (ending != null) return;
        keeper.Move();
        clock += Time.deltaTime;
        float dusk = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(daySeconds * .55f, daySeconds, clock));
        landscape.color = Color.Lerp(Color.white, new Color(.36f,.43f,.64f), dusk);
        bool interact = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        prompt = "";
        foreach (var bed in beds)
        {
            if (!Near(bed.transform)) continue;
            prompt = bed.Ready ? "E   Gather reeds" : "Reeds are regrowing";
            if (interact && bed.Ready) { bed.Harvest(); reeds++; }
            break;
        }
        foreach (var site in shelters)
        {
            if (site.Built || !Near(site.transform)) continue;
            prompt = $"E   Build shelter  ({shelterCost} reeds)";
            if (interact && reeds >= shelterCost) { reeds -= shelterCost; site.Build(); built++; }
            break;
        }
        if (clock < daySeconds) return;
        if (built < tide) ending = "The tide overtook the camp.";
        else if (tide == shelters.Length) ending = "All households sheltered. The marsh endures.";
        else { tide++; clock = 0; }
    }

    bool Near(Transform target) => Mathf.Abs(keeper.transform.position.x - target.position.x) <= 1.05f;

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(14, 12, Mathf.Min(540, Screen.width - 28), 135), GUI.skin.box);
        GUILayout.Label($"REEDWATCH     Tide {tide}/{shelters.Length}     {Mathf.Max(0, Mathf.CeilToInt(daySeconds - clock))}s     Reeds {reeds}");
        GUILayout.Label($"Have {tide} shelter(s) ready before high tide. Built: {built}");
        GUILayout.Label(ending ?? (prompt.Length > 0 ? prompt : "A / D or arrows to walk     E to gather or build"));
        if (ending != null && GUILayout.Button("Begin again"))
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        GUILayout.EndArea();
    }
}
