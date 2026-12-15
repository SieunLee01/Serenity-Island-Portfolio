using UnityEngine;

/// <summary>
/// Put on the "FX Showcase" parent. In Play mode its child effects are kept alive and replay
/// after finishing. Set at runtime only, so the prefab instances carry no extra overrides.
/// </summary>
public class FXShowcase : MonoBehaviour
{
    public float replayDelay = 1f;

    void Awake()
    {
        foreach (var fx in GetComponentsInChildren<FXAutoDestroy>(true))
        {
            fx.destroyWhenFinished = false;
            fx.replayDelay = replayDelay;
        }
    }
}
