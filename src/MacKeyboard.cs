using System;
using System.Runtime.InteropServices;

namespace Loupedeck.MorningDawControlsPlugin;

internal static class MacKeyboard
{
    private const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private static readonly IntPtr LayoutDataProperty = Marshal.ReadIntPtr(
        NativeLibrary.GetExport(NativeLibrary.Load(Carbon), "kTISPropertyUnicodeKeyLayoutData"));

    internal static bool SendMinus() => FindMinusKey() is ushort keyCode && PostKey(keyCode);

    internal static ushort? FindMinusKey()
    {
        var source = TISCopyCurrentKeyboardLayoutInputSource();
        if (source == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var data = TISGetInputSourceProperty(source, LayoutDataProperty);
            if (data == IntPtr.Zero)
            {
                return null;
            }

            var layout = CFDataGetBytePtr(data);
            var keyboardType = (uint)LMGetKbdType();
            var characters = new ushort[4];
            for (ushort keyCode = 0; keyCode < 128; keyCode++)
            {
                // Prefer the main keyboard's minus key over the numeric keypad's key.
                if (keyCode == 78)
                {
                    continue;
                }

                uint deadKey = 0;
                var status = UCKeyTranslate(layout, keyCode, 0, 0, keyboardType,
                    1, ref deadKey, (uint)characters.Length, out var length, characters);
                if (status == 0 && length == 1 && characters[0] == '-')
                {
                    return keyCode;
                }
            }

            return null;
        }
        finally
        {
            CFRelease(source);
        }
    }

    internal const ulong Shift = 1UL << 17;
    internal const ulong Command = 1UL << 20;

    internal static bool CanPostEvents() => CGPreflightPostEventAccess();

    internal static bool PostKey(ushort keyCode, ulong modifiers = 0)
    {
        if (!CanPostEvents())
        {
            return false;
        }

        // Send the modifier transitions as well as the flags on the main key event.
        ushort modifierKey = modifiers == Command ? (ushort)55 : (ushort)56;
        if (modifiers != 0 && !PostEvent(modifierKey, true, modifiers))
        {
            return false;
        }

        try
        {
            return PostEvent(keyCode, true, modifiers) && PostEvent(keyCode, false, modifiers);
        }
        finally
        {
            if (modifiers != 0)
            {
                PostEvent(modifierKey, false, 0);
            }
        }
    }

    private static bool PostEvent(ushort keyCode, bool keyDown, ulong modifiers)
    {
        var keyEvent = CGEventCreateKeyboardEvent(IntPtr.Zero, keyCode, keyDown);
        if (keyEvent == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            CGEventSetFlags(keyEvent, modifiers);
            CGEventPost(0, keyEvent);
            return true;
        }
        finally
        {
            CFRelease(keyEvent);
        }
    }

    [DllImport(CoreGraphics)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool CGPreflightPostEventAccess();

    [DllImport(Carbon)]
    private static extern IntPtr TISCopyCurrentKeyboardLayoutInputSource();

    [DllImport(Carbon)]
    private static extern IntPtr TISGetInputSourceProperty(IntPtr source, IntPtr property);

    [DllImport(Carbon)]
    private static extern byte LMGetKbdType();

    [DllImport(Carbon)]
    private static extern int UCKeyTranslate(IntPtr layout, ushort keyCode, ushort action,
        uint modifiers, uint keyboardType, uint options, ref uint deadKey, uint maxLength,
        out uint length, [Out] ushort[] characters);

    [DllImport(CoreFoundation)]
    private static extern IntPtr CFDataGetBytePtr(IntPtr data);

    [DllImport(CoreFoundation)]
    private static extern void CFRelease(IntPtr value);

    [DllImport(CoreGraphics)]
    private static extern IntPtr CGEventCreateKeyboardEvent(
        IntPtr source, ushort keyCode, [MarshalAs(UnmanagedType.U1)] bool keyDown);

    [DllImport(CoreGraphics)]
    private static extern void CGEventSetFlags(IntPtr keyEvent, ulong flags);

    [DllImport(CoreGraphics)]
    private static extern void CGEventPost(uint tap, IntPtr keyEvent);
}
