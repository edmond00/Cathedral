using System.Collections.Generic;
using Cathedral;

namespace Cathedral.Game.Narrative;

/// <summary>
/// Shared situational context for the thinking pipeline's prompts. The choices themselves (what is
/// looked at, the goal, the means) are computed by the fit (<c>Cathedral.Game.Narrative.Fit</c>)
/// and no prompt asks for one, so all a prompt needs from here is <see cref="SituationLine"/>.
/// </summary>
public class ThinkingPromptConstructor
{
}
