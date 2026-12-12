using Content.Shared._Starlight.Admeme.MedTak.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Prototypes;
using Content.Client.Graphics;
using Robust.Client.Graphics;
using Robust.Shared.Timing;

namespace Content.Client._Starlight.Admeme.MedTak;

/// <summary>
/// Client half of the shader managment, handles attaching the post shader and manages the vaues.
/// </summary>
public sealed partial class MedTakDropShaderSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IGameTiming _time = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    private static readonly ProtoId<ShaderPrototype> _shaderProto = "MedTakDrop";
    private ShaderInstance _shader = default!;

    public override void Initialize()
    {
        base.Initialize();

        _shader = _proto.Index(_shaderProto).InstanceUnique();
    }

    [SubscribeLocalEvent]
    private void OnStartup(Entity<MedTakDropEffectComponent> ent, ref ComponentStartup args)
    {
        if (!TryComp<SpriteComponent>(ent, out var sprite))
            return;

        _sprite.SetPostShader(sprite, new SpriteComponent.PostShaderArgs(ContentPostShaderIds.MedTakDrop, _shader)
        {
            RaiseShaderEvent = true,
            Before = ContentPostShaderIds.BeforeOutlines,
        });
    }

    [SubscribeLocalEvent]
    private void BeforeRender(Entity<MedTakDropEffectComponent> ent, ref BeforePostShaderRenderEvent args)
    {
        if (args.Id != ContentPostShaderIds.MedTakDrop)
            return;

        ent.Comp.ClientStartTime ??= _time.CurTime;

        var elapsed = (_time.CurTime - ent.Comp.ClientStartTime.Value).TotalSeconds / ent.Comp.Duration.TotalSeconds;

        _shader.SetParameter("progress", (float)Math.Clamp(1 - elapsed, 0, 1));
        _shader.SetParameter("strength", (float)Math.Clamp(1 - (elapsed * elapsed), 0, 1) * ent.Comp.MaxStrength);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<MedTakDropEffectComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        if (!TryComp<SpriteComponent>(ent, out var sprite))
            return;

        _sprite.RemovePostShader((ent, sprite), ContentPostShaderIds.MedTakDrop);
    }
}
