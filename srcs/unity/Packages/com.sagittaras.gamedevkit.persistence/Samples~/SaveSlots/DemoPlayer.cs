#nullable enable
using Sagittaras.Persistence.Attributes;
using UnityEngine;

namespace Sagittaras.Persistence.Samples.SaveSlots
{
    /// <summary>
    ///     State of the player as written into the save - a plain object of its own.
    /// </summary>
    public class DemoPlayerState
    {
        /// <summary>
        ///     Position of the player; written as <c>{ "x", "y", "z" }</c> by the Unity value converter.
        /// </summary>
        public Vector3 Position { get; set; }

        /// <summary>
        ///     Color of the player; written as <c>{ "r", "g", "b", "a" }</c>.
        /// </summary>
        public Color Color { get; set; }
    }

    /// <summary>
    ///     A component persisting as a whole state object - the way to go when the state lives in the engine
    ///     (a transform, a renderer) rather than in properties of its own.
    /// </summary>
    /// <remarks>
    ///     <see cref="IBeforePersistentLoad"/> puts the player back to the start before every load. A slot that
    ///     holds nothing for the player - a new game - never calls <see cref="RestoreState"/>, so without the reset
    ///     the player would keep whatever the previously loaded slot left behind.
    /// </remarks>
    [PersistentClass("player")]
    public sealed class DemoPlayer : MonoBehaviour, ISaveable<DemoPlayerState>, IBeforePersistentLoad
    {
        /// <summary>
        ///     How far from the middle of the arena the player may go.
        /// </summary>
        private const float Reach = 4f;

        private static readonly Color StartColor = new(0.95f, 0.75f, 0.2f);

        [SerializeField]
        private SpriteRenderer? _renderer;

        /// <summary>
        ///     Current color of the player.
        /// </summary>
        public Color Color => Renderer.color;

        private SpriteRenderer Renderer => _renderer != null ? _renderer : _renderer = GetComponent<SpriteRenderer>();

        /// <summary>
        ///     Moves the player by a step, staying within the arena.
        /// </summary>
        /// <param name="step">Step to move by, in world units.</param>
        public void Move(Vector2 step)
        {
            transform.position = Clamp(transform.position + (Vector3)step);
        }

        /// <summary>
        ///     Gives the player a random bright color.
        /// </summary>
        public void RandomizeColor()
        {
            Renderer.color = Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.8f, 1f);
        }

        /// <inheritdoc />
        public DemoPlayerState CaptureState()
        {
            return new DemoPlayerState { Position = transform.position, Color = Renderer.color };
        }

        /// <inheritdoc />
        public void RestoreState(DemoPlayerState state)
        {
            transform.position = Clamp(state.Position);
            Renderer.color = state.Color;
        }

        /// <inheritdoc />
        public void BeforePersistentLoad()
        {
            transform.position = Vector3.zero;
            Renderer.color = StartColor;
        }

        private static Vector3 Clamp(Vector3 position)
        {
            return new Vector3(Mathf.Clamp(position.x, -Reach, Reach), Mathf.Clamp(position.y, -Reach, Reach), 0f);
        }
    }
}
