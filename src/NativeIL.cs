using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace OneMoreDawn
{
    internal static class NativeIL
    {
        internal static List<CodeInstruction> InsertAfter(IEnumerable<CodeInstruction> instructions,
            Func<CodeInstruction, bool> matches, params CodeInstruction[] additions)
        {
            var code = instructions.ToList();
            int index = SingleSite(code, matches);
            code.InsertRange(index + 1, additions);
            return code;
        }

        internal static int SingleSite(List<CodeInstruction> code, Func<CodeInstruction, bool> matches)
        {
            int index = code.FindIndex(instruction => matches(instruction));
            if (index < 0 || code.FindIndex(index + 1, instruction => matches(instruction)) >= 0)
                throw new InvalidOperationException("Expected a unique native instruction.");
            return index;
        }

        internal static IEnumerable<CodeInstruction> ReplaceCall(IEnumerable<CodeInstruction> instructions,
            MethodInfo original, MethodInfo replacement)
        {
            var code = instructions.ToList();
            var site = code[SingleSite(code, instruction => instruction.Calls(original))];
            site.opcode = OpCodes.Call;
            site.operand = replacement;
            return code;
        }
    }
}
