using Content.Shared._Starlight.Admeme.MedTak.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Starlight.Admeme.MedTak;

public sealed partial class MedTakDropShaderSystem : EntitySystem
{
    [Dependency] private IGameTiming _time = default!;
    public override void Update(float frameTime)
    {
        var markers = EntityQueryEnumerator<MedTakDropEffectComponent>();

        while (markers.MoveNext(out var uid, out var comp))
        {
            if (comp.StartTime + comp.Duration <= _time.CurTime)
            {
                RemCompDeferred(uid, comp);
            }
        }
    }
}
