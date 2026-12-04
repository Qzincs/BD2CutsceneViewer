using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace BD2CutsceneViewer
{
    internal sealed class MatchedMembers
    {
        internal MethodDefinition Show { get; set; }
        internal MethodDefinition Factory { get; set; }
        internal FieldDefinition PayloadInt { get; set; }
        internal FieldDefinition Resource { get; set; }
        internal FieldDefinition Category { get; set; }
        internal FieldDefinition Mode { get; set; }
        internal FieldDefinition CostumeId { get; set; }
    }

    internal sealed class AssemblyMatcher
    {
        private readonly TextWriter report;

        internal AssemblyMatcher(TextWriter report)
        {
            this.report = report;
        }

        internal MatchedMembers Match(ModuleDefinition module)
        {
            var viewer = module.GetType("CutsceneViewerUI");
            if (viewer == null)
            {
                report.WriteLine("CutsceneViewerUI: no match");
                return null;
            }

            var factories = module.GetTypes().SelectMany(t => t.Methods).Where(IsFactorySignature).ToList();
            var factory = Unique("Viewer factory (forwards to the UI overload)", factories.Where(ForwardsToUiOverload));
            if (factory == null)
                PrintCandidates("Factory signature only", factories);

            var show = Unique("Show", viewer.Methods.Where(m => m.Name == "Show" && m.IsPublic &&
                !m.IsStatic && !m.HasGenericParameters && m.Parameters.Count == 2 &&
                m.Parameters[1].ParameterType.MetadataType == MetadataType.Boolean));
            if (show == null)
                return null;

            var payload = LocalType(module, show.Parameters[0].ParameterType);
            if (!HasPublicConstructor(payload))
            {
                report.WriteLine("Show payload: expected a local type with a public parameterless constructor.");
                return null;
            }
            report.WriteLine("Payload: " + payload.FullName);
            var fields = WritableFields(module, payload).ToList();
            var payloadInt = Unique("Payload int", fields.Where(IsInt));
            var resourceField = Unique("Payload resource", fields.Where(f =>
            {
                var type = LocalType(module, f.FieldType);
                if (!HasPublicConstructor(type))
                    return false;
                var members = WritableFields(module, type).ToList();
                return members.Any(IsInt) && members.Any(x => IsEnumField(module, x, "Costume", 11)) &&
                    members.Any(x => IsEnumField(module, x, "Movie", 1));
            }));
            if (resourceField == null)
                return null;

            var resource = LocalType(module, resourceField.FieldType);
            var resourceFields = WritableFields(module, resource).ToList();
            var category = Unique("Category (Costume = 11)", resourceFields.Where(f => IsEnumField(module, f, "Costume", 11)));
            var mode = Unique("Mode (Movie = 1)", resourceFields.Where(f => IsEnumField(module, f, "Movie", 1)));
            var ints = resourceFields.Where(IsInt).ToList();
            var reads = CostumeLookupInputs(viewer);
            var id = Unique("Costume ID (input to costume table lookup)", ints.Where(f => reads.Contains(f.FullName)));
            if (id == null)
                PrintCandidates("Resource int fields for manual review", ints);

            if (factory == null || payloadInt == null || category == null || mode == null || category == mode || id == null)
                return null;

            return new MatchedMembers
            {
                Show = show, Factory = factory, PayloadInt = payloadInt, Resource = resourceField,
                Category = category, Mode = mode, CostumeId = id
            };
        }

        private void PrintCandidates<T>(string label, List<T> candidates)
        {
            report.WriteLine($"{label}: {candidates.Count} candidate(s)");
            foreach (var candidate in candidates)
                report.WriteLine("  " + candidate);
        }

        private T Unique<T>(string label, IEnumerable<T> matches) where T : class
        {
            var candidates = matches.ToList();
            PrintCandidates(label, candidates);
            return candidates.Count == 1 ? candidates[0] : null;
        }

        private static TypeDefinition LocalType(ModuleDefinition module, TypeReference type)
        {
            return type != null && type.Scope == module ? module.GetType(type.FullName) : null;
        }

        private static bool HasPublicConstructor(TypeDefinition type)
        {
            return type != null && !type.IsAbstract && type.Methods.Any(m =>
                m.IsConstructor && m.IsPublic && !m.IsStatic && !m.HasParameters);
        }

        private static IEnumerable<FieldDefinition> WritableFields(ModuleDefinition module, TypeDefinition type)
        {
            for (; type != null; type = LocalType(module, type.BaseType))
                foreach (var field in type.Fields)
                    if (field.IsPublic && !field.IsStatic && !field.IsInitOnly && !field.IsLiteral)
                        yield return field;
        }

        private static bool IsInt(FieldDefinition field) => field.FieldType.MetadataType == MetadataType.Int32;

        private static bool IsEnumField(ModuleDefinition module, FieldDefinition field, string name, int value)
        {
            var type = LocalType(module, field.FieldType);
            return type != null && type.IsEnum && type.Fields.Any(f => f.Name == name && f.HasConstant &&
                Convert.ToDecimal(f.Constant) == value);
        }

        // Identify the costume ID by the costume table lookup immediately following the field load.
        private static HashSet<string> CostumeLookupInputs(TypeDefinition viewer)
        {
            var inputs = new HashSet<string>(StringComparer.Ordinal);
            foreach (var method in viewer.Methods.Where(m => m.HasBody))
            {
                foreach (var instruction in method.Body.Instructions)
                {
                    if (instruction.OpCode.Code != Code.Ldfld)
                        continue;
                    var next = instruction.Next;
                    while (next != null && next.OpCode.Code == Code.Nop)
                        next = next.Next;
                    if (next == null || (next.OpCode.Code != Code.Call && next.OpCode.Code != Code.Callvirt))
                        continue;
                    var lookup = (MethodReference)next.Operand;
                    if (lookup.ReturnType.FullName == "Proto.Design.common.CostumeDesignTable" &&
                        lookup.Parameters.Count == 1 && lookup.Parameters[0].ParameterType.MetadataType == MetadataType.Int32)
                        inputs.Add(((FieldReference)instruction.Operand).FullName);
                }
            }
            return inputs;
        }

        private static bool IsActionOf(GenericParameter parameter, TypeReference type)
        {
            return type is GenericInstanceType action && action.ElementType.FullName == "System.Action`1" &&
                action.GenericArguments.Count == 1 && action.GenericArguments[0] == parameter;
        }

        private static bool IsFactorySignature(MethodDefinition method)
        {
            if (!method.IsPublic || !method.IsStatic || method.ReturnType.MetadataType != MetadataType.Void ||
                method.GenericParameters.Count != 1 || method.Parameters.Count != 1)
                return false;
            var t = method.GenericParameters[0];
            return IsActionOf(t, method.Parameters[0].ParameterType) && t.Constraints.Count == 1 &&
                t.Constraints[0].FullName == "UnityEngine.Component" && t.Attributes == GenericParameterAttributes.NonVariant;
        }

        private static bool ForwardsToUiOverload(MethodDefinition method)
        {
            if (!method.HasBody)
                return false;
            foreach (var instruction in method.Body.Instructions)
            {
                if (instruction.OpCode.Code != Code.Call || !(instruction.Operand is GenericInstanceMethod call) ||
                    call.DeclaringType.FullName != method.DeclaringType.FullName || call.HasThis ||
                    call.ReturnType.MetadataType != MetadataType.Void || call.GenericArguments.Count != 1 ||
                    call.GenericArguments[0] != method.GenericParameters[0])
                    continue;
                var overload = call.ElementMethod;
                var args = overload.Parameters;
                if (overload.GenericParameters.Count == 1 && args.Count == 4 &&
                    IsActionOf(overload.GenericParameters[0], args[0].ParameterType) &&
                    args[1].ParameterType.MetadataType == MetadataType.String &&
                    args[2].ParameterType.MetadataType == MetadataType.Boolean &&
                    args[3].ParameterType.MetadataType == MetadataType.String)
                    return true;
            }
            return false;
        }
    }
}
