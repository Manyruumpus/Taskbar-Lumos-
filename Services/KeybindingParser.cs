using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace TaskbarLumos.Services
{
    public class KeybindingParser
    {
        public static ParsedKeybinding Parse(string keybindingString)
        {
            var parsed = new ParsedKeybinding();
            
            if (string.IsNullOrWhiteSpace(keybindingString))
                return parsed;

            // Split by + and clean up spaces
            var parts = keybindingString.Split('+')
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrEmpty(p))
                .ToList();

            foreach (var part in parts)
            {
                var lower = part.ToLowerInvariant();
                
                if (lower == "ctrl" || lower == "control")
                    parsed.RequiresCtrl = true;
                else if (lower == "alt")
                    parsed.RequiresAlt = true;
                else if (lower == "shift")
                    parsed.RequiresShift = true;
                else if (lower == "scroll")
                    parsed.RequiresScroll = true;
                // Add more as needed (for future hotkeys)
            }

            return parsed;
        }

        public static bool Matches(ParsedKeybinding binding, bool ctrlDown, bool altDown, bool shiftDown, bool isScroll)
        {
            // All required modifiers must match
            if (binding.RequiresCtrl != ctrlDown) return false;
            if (binding.RequiresAlt != altDown) return false;
            if (binding.RequiresShift != shiftDown) return false;
            if (binding.RequiresScroll && !isScroll) return false;

            return true;
        }
    }

    public class ParsedKeybinding
    {
        public bool RequiresCtrl { get; set; }
        public bool RequiresAlt { get; set; }
        public bool RequiresShift { get; set; }
        public bool RequiresScroll { get; set; }
    }
}
