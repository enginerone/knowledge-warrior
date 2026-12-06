using UnityEngine;
using UnityEngine.UI;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// Expands a UI Graphic's raycast hit box outward via <c>raycastPadding</c> so mobile
    /// players have forgiving touch targets without visually bloating compact controls.
    /// </summary>
    public static class UITapPadding
    {
        public static void Expand(Graphic graphic, float horizontal = 6f, float vertical = 5f)
        {
            if (graphic == null) return;
            graphic.raycastPadding = new Vector4(-horizontal, -vertical, -horizontal, -vertical);
        }
    }
}
