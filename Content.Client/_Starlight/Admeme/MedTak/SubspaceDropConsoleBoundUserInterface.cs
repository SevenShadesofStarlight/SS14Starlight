using Content.Shared._Starlight.Admeme.MedTak;
using Robust.Client.UserInterface;

namespace Content.Client._Starlight.Admeme.MedTak;

public sealed class SubspaceDropConsoleBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private SubspaceDropConsoleWindow? _window;

    public SubspaceDropConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<SubspaceDropConsoleWindow>();

        _window.OnDropConfirmed += SendConfirmMessage;
        _window.OnDropCancelled += SendCancelMessage;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is not SubspaceDropConsoleState consoleState)
            return;

        _window?.UpdateState(this, consoleState);
    }

    public void SendConfirmMessage(NetEntity netEnt) => SendMessage(new SubspaceDropConfirmMessage() { Target = netEnt });

    public void SendCancelMessage() => SendMessage(new SubspaceDropCancelMessage());
}
