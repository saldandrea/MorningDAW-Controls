namespace Loupedeck.MorningDawControlsPlugin;

public sealed class MorningDawControlsPlugin : Plugin
{
    public override bool HasNoApplication => false;

    public override void Load()
    {
        Log.Info($"macOS keyboard event access: {MacKeyboard.CanPostEvents()}");
    }
}

public sealed class MorningDawControlsApplication : ClientApplication
{
    protected override string GetBundleName() => "com.morningdaw.app";
}

public abstract class MorningDawShortcut(
    string label, string group, VirtualKeyCode key, ModifierKey modifier)
    : PluginDynamicCommand(label, label, group)
{
    protected override void RunCommand(string actionParameter)
    {
        if (Plugin.IsApplicationActive())
        {
            Plugin.ClientApplication.SendKeyboardShortcut(key, modifier);
        }
    }
}

public abstract class MorningDawModifiedShortcut(
    string label, string group, ushort keyCode, ulong modifiers,
    VirtualKeyCode fallbackKey, ModifierKey fallbackModifier)
    : PluginDynamicCommand(label, label, group)
{
    protected override void RunCommand(string actionParameter)
    {
        if (!Plugin.IsApplicationActive())
        {
            Plugin.Log.Info($"{GetType().Name}: ignored because MorningDAW is not active");
            return;
        }

        if (MacKeyboard.PostKey(keyCode, modifiers))
        {
            Plugin.Log.Info($"{GetType().Name}: sent macOS key {keyCode} with {fallbackModifier}");
        }
        else
        {
            Plugin.Log.Info($"{GetType().Name}: sent Logitech shortcut {fallbackModifier}+{fallbackKey}");
            Plugin.ClientApplication.SendKeyboardShortcut(fallbackKey, fallbackModifier);
        }
    }
}

public abstract class MorningDawDial(string label, int ticksPerStep, VirtualKeyCode forward, VirtualKeyCode backward)
    : PluginDynamicAdjustment(label, label, "Navigation", hasReset: false)
{
    private int pendingTicks;

    protected override void ApplyAdjustment(string actionParameter, int diff)
    {
        if (!Plugin.IsApplicationActive())
        {
            pendingTicks = 0;
            return;
        }

        // Preserve small movements and cap batched input at one step per event.
        var ticks = pendingTicks + (long)diff;
        pendingTicks = (int)(ticks % ticksPerStep);
        if (System.Math.Abs(ticks) >= ticksPerStep)
        {
            SendStep(ticks > 0 ? forward : backward);
        }
    }

    protected virtual void SendStep(VirtualKeyCode key)
    {
        Plugin.ClientApplication.SendKeyboardShortcut(key, ModifierKey.None);
    }
}

public sealed class PlayCommand()
    : MorningDawShortcut("Play / Stopp", "Transport", VirtualKeyCode.Space, ModifierKey.None)
{
}

public sealed class LoopCommand()
    : MorningDawModifiedShortcut("Loop umschalten", "Transport", 37, MacKeyboard.Shift, VirtualKeyCode.KeyL, ModifierKey.Shift)
{
}

public sealed class StartCommand()
    : MorningDawShortcut("Zum Songanfang", "Transport", VirtualKeyCode.Home, ModifierKey.None)
{
}

public sealed class FitCommand()
    : MorningDawShortcut("Ganzer Song", "Ansicht", VirtualKeyCode.KeyF, ModifierKey.None)
{
}

public sealed class ArrangeCommand()
    : MorningDawModifiedShortcut("Arrangement", "Ansicht", 18, MacKeyboard.Command, VirtualKeyCode.Key1, ModifierKey.Command)
{
}

public sealed class PianoCommand()
    : MorningDawModifiedShortcut("Piano Roll", "Ansicht", 19, MacKeyboard.Command, VirtualKeyCode.Key2, ModifierKey.Command)
{
}

public sealed class ClipCommand()
    : MorningDawModifiedShortcut("Clip-Editor", "Ansicht", 20, MacKeyboard.Command, VirtualKeyCode.Key3, ModifierKey.Command)
{
}

public sealed class MixerCommand()
    : MorningDawModifiedShortcut("Mixer", "Ansicht", 26, MacKeyboard.Command, VirtualKeyCode.Key7, ModifierKey.Command)
{
}

public sealed class PlayheadAdjustment()
    : MorningDawDial("Abspielposition", 2, VirtualKeyCode.Period, VirtualKeyCode.Comma)
{
}

public sealed class ZoomAdjustment()
    : MorningDawDial("Timeline-Zoom", 4, VirtualKeyCode.Equals, VirtualKeyCode.Minus)
{
    protected override void SendStep(VirtualKeyCode key)
    {
        if (key == VirtualKeyCode.Equals)
        {
            base.SendStep(key);
        }
        else if (!MacKeyboard.SendMinus())
        {
            Plugin.ClientApplication.SendKeyboardShortcut('-', ModifierKey.None);
        }
    }
}
