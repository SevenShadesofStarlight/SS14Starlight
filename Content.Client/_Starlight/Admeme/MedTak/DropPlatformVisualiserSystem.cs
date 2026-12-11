
using Content.Shared._Starlight.Admeme.MedTak;
using Content.Shared._Starlight.Admeme.MedTak.Components;
using Robust.Client.Animations;
using Robust.Client.GameObjects;

namespace Content.Client._Starlight.Admeme.MedTak;

public sealed partial class DropPlatformVisualiserSystem : VisualizerSystem<SubspaceDropPlatformComponent>
{
    protected override void OnAppearanceChange(EntityUid uid, SubspaceDropPlatformComponent comp, ref AppearanceChangeEvent args)
    {
        if (!AppearanceSystem.TryGetData<bool>(uid, DropPlatformVisuals.GridActive, out var gridActive, args.Component) || args.Sprite is null)
            return;

        var spriteComp = (uid, args.Sprite);

        if (comp.GridActive is null)
        {
            SpriteSystem.LayerSetVisible(spriteComp, DropPlatformLayers.Grid, gridActive);
            SpriteSystem.LayerSetVisible(spriteComp, DropPlatformLayers.SubGrid, gridActive);

            comp.GridActive = gridActive;
            return;
        }

        if (comp.GridActive == gridActive)
            return;

        if (gridActive)
        {
            if (AnimationSystem.HasRunningAnimation(uid, SubspaceDropPlatformComponent.AnimationKey))
                AnimationSystem.Stop(uid, SubspaceDropPlatformComponent.AnimationKey);

            var activateAnimation = new Animation()
            {
                Length = TimeSpan.FromSeconds(0.2),
                AnimationTracks =
            {
                new AnimationTrackSpriteFlick()
                {
                    LayerKey = DropPlatformLayers.Grid,
                    KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame("grid-activating", 0f) , new AnimationTrackSpriteFlick.KeyFrame("grid", 0.15f) }
                },
                new AnimationTrackSpriteFlick()
                {
                    LayerKey = DropPlatformLayers.SubGrid,
                    KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame("platform-off", 0f), new AnimationTrackSpriteFlick.KeyFrame("subgrid", 0.15f) }
                }
            }
            };

            ToggleVisibility(spriteComp, gridActive);
            AnimationSystem.Play(uid, activateAnimation, SubspaceDropPlatformComponent.AnimationKey);

            comp.GridActive = gridActive;
        }
        else
        {
            if (AnimationSystem.HasRunningAnimation(uid, SubspaceDropPlatformComponent.AnimationKey))
                AnimationSystem.Stop(uid, SubspaceDropPlatformComponent.AnimationKey);

            var deactivateAnimation = new Animation()
            {
                Length = TimeSpan.FromSeconds(0.15),
                AnimationTracks =
            {
                new AnimationTrackSpriteFlick()
                {
                    LayerKey = DropPlatformLayers.Grid,
                    KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame("grid-deactivating", 0f)}
                },
                new AnimationTrackSpriteFlick()
                {
                    LayerKey = DropPlatformLayers.SubGrid,
                    KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame("subgrid", 0f), new AnimationTrackSpriteFlick.KeyFrame("platform-off", 0.05f) }
                }
            }
            };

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

        ToggleVisibility((ent, spriteComp), ent.Comp.GridActive.Value);
    }

    private void ToggleVisibility(Entity<SpriteComponent?> ent, bool state)
    {
        SpriteSystem.LayerSetVisible(ent, DropPlatformLayers.Grid, state);
        SpriteSystem.LayerSetVisible(ent, DropPlatformLayers.SubGrid, state);
    }
}
