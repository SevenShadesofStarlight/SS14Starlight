using Content.Shared._Starlight.Admeme.MedTak.Components;
using Content.Shared._Starlight.Admeme.MedTak;
using Robust.Client.GameObjects;
using Robust.Client.Animations;

namespace Content.Client._Starlight.Admeme.MedTak;

public sealed partial class DropPlatformVisualiserSystem : VisualizerSystem<SubspaceDropPlatformComponent>
{
    // RSI states
    private const string OffState = "platform-off";
    private const string ActivatingState = "grid-activating";
    private const string DeactivatingState = "grid-deactivating";
    private const string GridState = "grid";
    private const string SubGridState = "subgrid";

    // Activation constants
    private static readonly TimeSpan _activatingLength = TimeSpan.FromSeconds(0.2);
    private const float ActivatingKeyframe = 0.15f;
    private static readonly Animation _activatingAnimation = new()
    {
        Length = _activatingLength,
        AnimationTracks =
            {
                new AnimationTrackSpriteFlick()
                {
                    LayerKey = DropPlatformLayers.Grid,
                    KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame(ActivatingState, 0f) , new AnimationTrackSpriteFlick.KeyFrame(GridState, ActivatingKeyframe) }
                },
                new AnimationTrackSpriteFlick()
                {
                    LayerKey = DropPlatformLayers.SubGrid,
                    KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame(OffState, 0f), new AnimationTrackSpriteFlick.KeyFrame(SubGridState, ActivatingKeyframe) }
                }
            }
    };

    // Deactivation constants
    private static readonly TimeSpan _deactivatingLength = TimeSpan.FromSeconds(0.15);
    private const float DeactivatingKeyframe = 0.05f;
    private static readonly Animation _deactivatingAnimation = new()
    {
        Length = _deactivatingLength,
        AnimationTracks =
            {
                new AnimationTrackSpriteFlick()
                {
                    LayerKey = DropPlatformLayers.Grid,
                    KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame(DeactivatingState, 0f)}
                },
                new AnimationTrackSpriteFlick()
                {
                    LayerKey = DropPlatformLayers.SubGrid,
                    KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame(SubGridState, 0f), new AnimationTrackSpriteFlick.KeyFrame(OffState, DeactivatingKeyframe) }
                }
            }
    };

    protected override void OnAppearanceChange(EntityUid uid, SubspaceDropPlatformComponent comp, ref AppearanceChangeEvent args)
    {
        if (!AppearanceSystem.TryGetData<bool>(uid, DropPlatformVisuals.GridActive, out var gridActive, args.Component) || args.Sprite is null)
            return;

        var spriteComp = (uid, args.Sprite);

        if (comp.GridActive is null)
        {
            // First time check
            SpriteSystem.LayerSetVisible(spriteComp, DropPlatformLayers.Grid, gridActive);
            SpriteSystem.LayerSetVisible(spriteComp, DropPlatformLayers.SubGrid, gridActive);

            comp.GridActive = gridActive;
            return;
        }

        if (comp.GridActive == gridActive)
            return;

        if (AnimationSystem.HasRunningAnimation(uid, SubspaceDropPlatformComponent.AnimationKey))
            AnimationSystem.Stop(uid, SubspaceDropPlatformComponent.AnimationKey);

        if (gridActive)
        {
            var activateAnimation = _activatingAnimation;

            SetGridVisible(spriteComp, gridActive);
            AnimationSystem.Play(uid, activateAnimation, SubspaceDropPlatformComponent.AnimationKey);

            comp.GridActive = gridActive;
        }
        else
        {
            var deactivateAnimation = _deactivatingAnimation;

            AnimationSystem.Play(uid, deactivateAnimation, SubspaceDropPlatformComponent.AnimationKey);

            comp.GridActive = gridActive;
        }
    }

    [SubscribeLocalEvent]
    private void OnAnimationCompleted(Entity<SubspaceDropPlatformComponent> ent, ref AnimationCompletedEvent args)
    {
        if (args.Key != SubspaceDropPlatformComponent.AnimationKey
            || !args.Finished
            || ent.Comp.GridActive is null
            || !TryComp<SpriteComponent>(ent, out var spriteComp))
            return;

        SetGridVisible((ent, spriteComp), ent.Comp.GridActive.Value);
    }

    private void SetGridVisible(Entity<SpriteComponent?> ent, bool state)
    {
        SpriteSystem.LayerSetVisible(ent, DropPlatformLayers.Grid, state);
        SpriteSystem.LayerSetVisible(ent, DropPlatformLayers.SubGrid, state);
    }
}
