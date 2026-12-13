using SFML.Graphics;
using SoftyEngine.Core;

namespace SoftyEngine.Rendering;

/// <summary>Draws the springs of the entity's <see cref="Physics.Bodies.SoftBody"/> as lines.</summary>
public sealed class SoftBodyRenderer : Component
{
    private readonly Color[] _springColors;

    /// <param name="springColors">One colour per spring, in order; springs without one are drawn white.</param>
    public SoftBodyRenderer(IEnumerable<Color>? springColors = null)
    {
        _springColors = springColors?.ToArray() ?? [];
    }

    public Color SpringColor(int index) => index < _springColors.Length ? _springColors[index] : Color.White;
}
