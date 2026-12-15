using UnityEngine;

/// <summary>
/// Plays the effect when enabled and, for one-shot effects, destroys the GameObject
/// once every particle system in the hierarchy has finished.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class FXAutoDestroy : MonoBehaviour
{
    [Tooltip("Off for looping effects (embers, ambient twinkle) so they stay alive.")]
    public bool destroyWhenFinished = true;

    [Tooltip("When not destroying: replay the effect this many seconds after it finishes (0 = never). Used by the scene showcase.")]
    public float replayDelay = 0f;

    ParticleSystem _root;
    float _age;
    float _idle;

    void Awake()
    {
        _root = GetComponent<ParticleSystem>();
    }

    void OnEnable()
    {
        _age = 0f;
        Replay();
    }

    /// <summary>Restarts the whole effect from the first frame.</summary>
    public void Replay()
    {
        if (_root == null) _root = GetComponent<ParticleSystem>();
        _root.Clear(true);
        _root.Play(true);
    }

    void Update()
    {
        _age += Time.deltaTime;
        if (_age < 0.1f || _root.IsAlive(true))
        {
            _idle = 0f;
            return;
        }

        if (destroyWhenFinished)
        {
            Destroy(gameObject);
        }
        else if (replayDelay > 0f)
        {
            _idle += Time.deltaTime;
            if (_idle >= replayDelay)
            {
                _idle = 0f;
                _age = 0f;
                Replay();
            }
        }
    }
}
