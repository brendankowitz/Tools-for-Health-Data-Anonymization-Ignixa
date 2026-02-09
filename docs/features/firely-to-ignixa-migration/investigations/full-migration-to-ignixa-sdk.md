# Investigation: Full Migration to Ignixa SDK

**Feature**: firely-to-ignixa-migration
**Status**: In Progress
**Created**: 2026-02-08

## Approach

Completely replace all Firely SDK dependencies (`Hl7.Fhir.R4` v5.12.0, `Hl7.Fhir.STU3` v5.12.0, `Hl7.Fhir.Base` v5.12.0) with Ignixa SDK packages (`Ignixa.Abstractions`, `Ignixa.Serialization`, `Ignixa.FhirPath`, `Ignixa.Specification`, `Ignixa.Validation`, `Ignixa.FhirMappingLanguage`). This involves migrating the core element model, serialization, FHIRPath evaluation, and validation layers to use Ignixa's `IElement`/`ResourceJsonNode`/`IJsonNodeMutator`-based architecture instead of Firely's `ElementNode`/`ITypedElement`/POCO model.

### Key Architectural Insight

While Ignixa's `IElement` is read-only, **Ignixa provides a full mutation layer** via:
1. **`IJsonNodeMutator`** (`Ignixa.FhirMappingLanguage.Mutator`) — Schema-aware, FHIRPath-driven mutation engine supporting `SetProperty`, `DeleteProperty`, `InsertIntoArray`, `ReplaceArrayElement`, and `EnsurePropertyPath`
2. **`IElement.Meta<JsonNode>()`** — Extracts the underlying mutable `System.Text.Json.Nodes.JsonNode` from any `IElement`, enabling direct JSON-level mutations
3. **`ResourceJsonNode.MutableNode`** — Direct access to the mutable `JsonObject` backing any parsed FHIR resource

This means the mutation pattern shifts from Firely's `ElementNode.Value = x` to Ignixa's `mutator.SetProperty(resource, fhirPath, value)` or direct `element.Meta<JsonNode>()` manipulation. Both patterns are **fully supported and production-tested** in Ignixa (used by FHIR PATCH and FHIR Mapping Language operations).

### Migration Strategy: Bottom-Up with Mutator Integration

1. **Phase 1 - Introduce Ignixa packages alongside Firely** (using `Ignixa.Extensions.FirelySdk5` as bridge)
2. **Phase 2 - Migrate serialization layer** (`FhirJsonNode` → `ResourceJsonNode`)
3. **Phase 3 - Migrate element model** (`ElementNode` → `ResourceJsonNode` + `IJsonNodeMutator` for mutations)
4. **Phase 4 - Migrate FHIRPath evaluation** (`Hl7.FhirPath` → `Ignixa.FhirPath`)
5. **Phase 5 - Migrate specification/metadata** (`PocoStructureDefinitionSummaryProvider` → `R4CoreSchemaProvider`/`STU3CoreSchemaProvider`)
6. **Phase 6 - Migrate validation** (`DotNetAttributeValidation` → `Ignixa.Validation`)
7. **Phase 7 - Replace POCO model usage** (`Meta`/`Coding` → JSON construction via `JsonNode`)
8. **Phase 8 - Remove all Firely references + Newtonsoft.Json**

---

## Dependency Surface Analysis

### Current Firely Package References

| Project | Firely Packages | Version |
|---|---|---|
| R4.Core | `Hl7.Fhir.R4`, `Hl7.Fhir.Base` | 5.12.0 |
| Stu3.Core | `Hl7.Fhir.STU3`, `Hl7.Fhir.Base` | 5.12.0 |
| R4.Core.UnitTests | `Hl7.Fhir.R4`, `Hl7.Fhir.Base` | 5.12.0 |
| Stu3.Core.UnitTests | `Hl7.Fhir.STU3`, `Hl7.Fhir.Base` | 5.12.0 |

### Proposed Ignixa Package References

| Purpose | Ignixa Package | Replaces |
|---|---|---|
| Core abstractions | `Ignixa.Abstractions` | `Hl7.Fhir.Base` (ITypedElement, IElementDefinitionSummary) |
| JSON serialization | `Ignixa.Serialization` | `Hl7.Fhir.Serialization` (FhirJsonNode, FhirJsonParser) |
| FHIRPath engine | `Ignixa.FhirPath` | `Hl7.FhirPath` (FhirPathCompiler, SymbolTable) |
| FHIR specifications | `Ignixa.Specification` | `Hl7.Fhir.R4` / `Hl7.Fhir.STU3` (ModelInfo, PocoStructureDefinitionSummaryProvider) |
| Validation | `Ignixa.Validation` | `Hl7.Fhir.Validation` (DotNetAttributeValidation) |
| Mutation engine | `Ignixa.FhirMappingLanguage` | `Hl7.Fhir.ElementModel` (ElementNode mutable operations) |

### Firely API Usage by Category (65 files)

| Firely API | Usage Count | Criticality | Migration Difficulty |
|---|---|---|---|
| `ElementNode` (mutable tree) | 23+ files | **CRITICAL** | **MEDIUM** (was HIGH — Mutator resolves) |
| `ITypedElement` (read-only interface) | 23+ files | **CRITICAL** | **LOW** |
| `FhirPathCompiler` / `SymbolTable` | 15+ files | **CRITICAL** | **MEDIUM** |
| `ModelInfo` (type metadata) | 10+ files | **HIGH** | **LOW** |
| `FhirJsonNode` / `FhirJsonParser` | 10+ files | **HIGH** | **LOW** |
| `FhirJsonSerializer` / `.ToJson()` | 10+ files | **HIGH** | **LOW** |
| `PocoStructureDefinitionSummaryProvider` | 8+ files | **HIGH** | **LOW** |
| `Resource` / `Meta` / `Coding` POCOs | 8+ files | **MEDIUM** | **MEDIUM** (was HIGH — Meta<JsonNode> resolves) |
| `DotNetAttributeValidation` | 3+ files | **LOW** | **LOW** |
| `IElementDefinitionSummary` | 2+ files | **LOW** | **LOW** |

---

## Detailed API Mapping: Firely to Ignixa

### 1. Element Model — `ElementNode` Mutations (CRITICAL, MEDIUM difficulty)

**Current Usage (Firely):**
```csharp
ElementNode resourceNode = ElementNode.FromElement(element);
resourceNode.Value = "new value";           // MUTATE value
resourceNode.Add(provider, childNode);       // ADD child
resourceNode.Remove(childNode);              // REMOVE child
resourceNode.Replace(provider, old, new);    // REPLACE child
```

**Ignixa Equivalent — Two approaches:**

**Approach A: `IJsonNodeMutator` (Schema-aware, FHIRPath-driven):**
```csharp
var resource = ResourceJsonNode.Parse(json);
var mutator = new JsonNodeMutator(evaluator, parser, () => schema);

// Set value
mutator.SetProperty(resource, "Patient.name[0].family", JsonValue.Create("Doe"));

// Add child (auto-detects array via schema)
mutator.SetProperty(resource, "Patient.name", nameJsonNode, PropertyMutationMode.Append);

// Remove child
mutator.DeleteProperty(resource, "Patient.name[1]");

// Insert at index
mutator.InsertIntoArray(resource, "Patient.name", nameJsonNode, index: 0);

// Replace array element
mutator.ReplaceArrayElement(resource, "Patient.name[0]", newNameJsonNode);

// Ensure path exists (creates intermediates)
mutator.EnsurePropertyPath(resource, "Patient.contact[0].name");
```

**Approach B: Direct `Meta<JsonNode>()` mutation:**
```csharp
var element = resource.ToElement(schema);
// Navigate via IElement, then mutate via underlying JsonNode
var nameElement = element.Children("name").First();
var jsonNode = nameElement.Meta<JsonNode>();  // Get mutable JsonNode
// Direct System.Text.Json mutation
((JsonObject)jsonNode)["family"] = "Doe";
```

**Gap**: RESOLVED — The `IJsonNodeMutator` is a production-grade mutation service that covers all `ElementNode` mutation patterns. The `Meta<JsonNode>()` path provides escape-hatch direct mutation. Both are used in production by Ignixa's FHIR PATCH and FHIR Mapping Language implementations.

**Migration Pattern for Processors:**
```csharp
// BEFORE (Firely)
public ProcessResult Process(ElementNode node, ProcessContext context, ...)
{
    node.Value = null;  // Redact
}

// AFTER (Ignixa) - Option A: Direct JsonNode via Meta<>()
public ProcessResult Process(ResourceJsonNode resource, IElement node, ProcessContext context, ...)
{
    var jsonNode = node.Meta<JsonNode>();
    if (jsonNode is JsonValue) {
        // For primitives, set parent property to null
        var parent = node.Parent.Meta<JsonObject>();
        parent[node.Name] = null;
    }
}

// AFTER (Ignixa) - Option B: Via Mutator
public ProcessResult Process(ResourceJsonNode resource, IElement node, ProcessContext context, ...)
{
    _mutator.SetProperty(resource, node.Location, (JsonNode?)null);
}
```

### 2. Read-Only Element Interface — `ITypedElement` → `IElement` (CRITICAL, LOW difficulty)

**Current Usage (Firely):**
```csharp
element.Children();          element.Name;
element.InstanceType;        element.Value;
element.Select("name.family");   // FHIRPath
```

**Ignixa Equivalent:**
```csharp
element.Children();          element.Name;
element.InstanceType;        element.Value;
// FHIRPath via evaluator (create extension methods for convenience)
evaluator.Evaluate(element, parser.Parse("name.family"));
```

**Gap**: LOW — Interface properties map directly. FHIRPath evaluation needs wrapper extension methods.

**Resolution**: Create extension methods wrapping `FhirPathEvaluator` with expression caching:
```csharp
public static IEnumerable<IElement> Select(this IElement element, string expression) { ... }
public static bool Predicate(this IElement element, string expression) { ... }
public static object? Scalar(this IElement element, string expression) { ... }
```

### 3. JSON Parsing — `FhirJsonNode.Parse()` (HIGH, LOW difficulty)

**Current (Firely):**
```csharp
FhirJsonNode.Parse(json).ToTypedElement(provider);
```

**Ignixa:**
```csharp
var resource = ResourceJsonNode.Parse(json);
var element = resource.ToElement(schema);
```

**Gap**: LOW — Direct equivalent. `ResourceJsonNode` also retains the mutable `JsonObject` for mutations.

### 4. JSON Serialization — `.ToJson()` (HIGH, LOW difficulty)

**Current (Firely):**
```csharp
return anonymizedElement.ToJson(new FhirJsonSerializationSettings { Pretty = true });
```

**Ignixa — via `ResourceJsonNode.MutableNode`:**
```csharp
// After mutations, serialize the underlying JsonObject
return resource.MutableNode.ToJsonString(new JsonSerializerOptions
{
    WriteIndented = settings?.IsPrettyOutput ?? false
});
```

**Gap**: LOW — Since all mutations happen on `ResourceJsonNode.MutableNode` (a `JsonObject`), serialization is just `ToJsonString()` with `System.Text.Json` options.

### 5. FHIR Model Metadata — `ModelInfo` (HIGH, LOW difficulty)

**Current (Firely):**
```csharp
ModelInfo.IsPrimitive(node.InstanceType);
ModelInfo.GetTypeForFhirType(node.InstanceType);
```

**Ignixa:**
```csharp
FhirTypeConstants.IsPrimitive(node.InstanceType);
// GetTypeForFhirType: no longer needed — SubstituteProcessor parses
// replacement values via ResourceJsonNode.Parse() instead of FhirJsonParser
```

**Gap**: LOW — `FhirTypeConstants` covers primitive checking. `GetTypeForFhirType()` becomes unnecessary when `SubstituteProcessor` switches to `ResourceJsonNode.Parse()` for replacement values.

### 6. FHIRPath Engine — `FhirPathCompiler` (CRITICAL, MEDIUM difficulty)

**Current (Firely):**
```csharp
FhirPathCompiler.DefaultSymbolTable.AddExtensionSymbols();
// Registers nodesByType() and nodesByName() at runtime
node.Select(rule.Path);
```

**Ignixa:**
```csharp
var parser = new FhirPathParser();
var evaluator = new FhirPathEvaluator();
var expression = parser.Parse(rule.Path);
var results = evaluator.Evaluate(element, expression);
```

**Gap**: MEDIUM — Custom functions (`nodesByType`, `nodesByName`) must be added to Ignixa's FHIRPath engine as `[FhirPathFunction]` decorated static methods (compile-time registration). This requires adding the functions to the Ignixa source and rebuilding.

**Resolution**: Add custom functions to Ignixa.FhirPath:
```csharp
[FhirPathFunction("nodesByType", arity: 2)]
public static IEnumerable<IElement> NodesByType(IEnumerable<IElement> nodes, string typeName)
{
    return nodes.SelfAndDescendantsWithoutSubResource()
               .Where(n => typeName.Equals(n.InstanceType));
}
```

### 7. POCO Model Classes — `Meta`, `Coding` (MEDIUM, MEDIUM difficulty)

**Current (Firely):**
```csharp
var meta = new Meta() { Security = new List<Coding>() { SecurityLabels.REDACT } };
var metaNode = ElementNode.FromElement(meta.ToTypedElement());
node.Replace(provider, oldMeta, metaNode);
```

**Ignixa — via `IJsonNodeMutator` + `Meta<JsonNode>()`:**
```csharp
// Build security tag as JsonNode
var securityTag = new JsonObject
{
    ["system"] = "http://terminology.hl7.org/CodeSystem/v3-ObservationValue",
    ["code"] = "REDACTED",
    ["display"] = "redacted"
};

// Add to meta.security array via mutator
mutator.SetProperty(resource, "meta.security", securityTag, PropertyMutationMode.Append);

// Or directly via Meta<JsonNode>():
var metaJsonNode = metaElement.Meta<JsonNode>() as JsonObject;
var securityArray = metaJsonNode?["security"] as JsonArray ?? new JsonArray();
securityArray.Add(securityTag);
metaJsonNode!["security"] = securityArray;
```

**Gap**: MEDIUM — No POCOs, but `IJsonNodeMutator.SetProperty()` with `Append` mode and direct `JsonObject` manipulation replace all POCO patterns cleanly. `SecurityLabels` constants become `JsonObject` factories instead of `Coding` instances.

### 8. Structure Definition Provider (HIGH, LOW difficulty)

**Current (Firely):** `PocoStructureDefinitionSummaryProvider`
**Ignixa:** `R4CoreSchemaProvider` / `STU3CoreSchemaProvider`

**Gap**: LOW — Direct replacement. Ignixa's schema providers are pre-compiled with O(1) lookup.

### 9. Validation (LOW, LOW difficulty)

**Current (Firely):** `DotNetAttributeValidation.TryValidate(resource, results, true)`
**Ignixa:** `Ignixa.Validation` schema-based validation with 4 depth levels

**Gap**: LOW — Ignixa validation is actually more comprehensive. Replace `DotNetAttributeValidation` with schema validation.

### 10. Shared Project Architecture — MAJOR SIMPLIFICATION

Ignixa supports all FHIR versions in a single package. This enables:

**Before (Firely — 18 FHIR projects):**
```
Shared.Core (.shproj)          → 65 shared files
  ├── R4.Core (.csproj)        → Hl7.Fhir.R4
  └── Stu3.Core (.csproj)      → Hl7.Fhir.STU3
[× 6 shared project groups]
```

**After (Ignixa — potentially 8 FHIR projects):**
```
Core (.csproj)                 → Ignixa.Specification (all versions)
  → R4CoreSchemaProvider()     → R4 support
  → STU3CoreSchemaProvider()   → STU3 support
  → R4BCoreSchemaProvider()    → R4B support (NEW — free)
  → R5CoreSchemaProvider()     → R5 support (NEW — free)
```

This eliminates 6 shared project groups and version-specific duplication. The only remaining version-specific code is `PerturbProcessor` (different age handling between R4/STU3), which can be parameterized.

---

## Tradeoffs

| Pros | Cons |
|------|------|
| Consolidate on SDK owned by project maintainers | Significant refactoring effort (~65 files) |
| Eliminate Firely SDK licensing/dependency | Learning curve for Mutator + Meta<JsonNode> patterns |
| Modern System.Text.Json (drop Newtonsoft.Json) | Loss of POCO model convenience (but JsonNode is sufficient) |
| Single package for all FHIR versions (R4+STU3+R4B+R5+R6) | Custom FHIRPath functions need compile-time registration |
| Optimized FHIRPath engine (compiled, 2-10x faster) | Testing effort to validate behavioral equivalence |
| Simplify shared project architecture (18 → ~8 projects) | Ignixa targets .NET 9 only (project targets net8.0+net9.0) |
| Schema-aware mutations via IJsonNodeMutator | Processor refactoring from ElementNode to Mutator pattern |
| Ignixa.Validation with 4-tier depth levels | Smaller community ecosystem |
| Performance gains across parsing, FHIRPath, schema lookup | — |
| Gain R4B, R5, R6 FHIR version support for free | — |

---

## Alignment

- [x] Follows architectural layering rules — Migration maintains existing layer separation
- [x] Developer Experience (works with minimal setup) — CLI and configuration unchanged
- [ ] Specification compliance — FHIRPath behavior must be verified equivalent
- [x] Consistent with existing patterns — Processor/Visitor/Factory patterns preserved (adapted to Mutator)

---

## Evidence

### 1. Ignixa SDK Capability Coverage (REVISED)

**Verified Available:**
- JSON parsing: `ResourceJsonNode.Parse()` → `IElement` via `.ToElement(schema)`
- JSON serialization: `ResourceJsonNode.MutableNode.ToJsonString()` with `JsonSerializerOptions`
- FHIRPath evaluation: `FhirPathParser` + `FhirPathEvaluator` with compiled mode (80% compile rate)
- Schema/specification: `R4CoreSchemaProvider`, `STU3CoreSchemaProvider`, `R4BCoreSchemaProvider`, `R5CoreSchemaProvider`, `R6CoreSchemaProvider`
- Validation: `Ignixa.Validation` with 4-tier depth levels and 14 check types
- **Mutable element model**: `IJsonNodeMutator` (SetProperty, DeleteProperty, InsertIntoArray, ReplaceArrayElement, EnsurePropertyPath)
- **Direct JsonNode access**: `IElement.Meta<JsonNode>()` extracts underlying mutable JsonNode
- **Schema-aware mutations**: `IJsonNodeMutator` uses `Func<ISchema>` for auto-detecting arrays vs single values
- Primitive type checking: `FhirTypeConstants` and `FhirPrimitiveExtensions`
- Firely interop bridge: `Ignixa.Extensions.FirelySdk5` for incremental migration

**Needs Work (non-blocking):**
- Custom FHIRPath functions: `nodesByType()` and `nodesByName()` must be added as `[FhirPathFunction]` methods in Ignixa source
- FHIRPath convenience extensions on `IElement`: `.Select()`, `.Predicate()`, `.Scalar()` wrapper methods
- `SelfAndDescendantsWithoutSubResource()` traversal: trivial port (change `ITypedElement` → `IElement` parameter type)

### 2. Cross-Check: Mutator Viability for Anonymization

The `IJsonNodeMutator` was validated against all 8 anonymization processor patterns:

| Processor | Mutation Pattern | Mutator API | Status |
|---|---|---|---|
| **RedactProcessor** | `node.Value = null` | `mutator.SetProperty(resource, path, null)` or `Meta<JsonNode>()` direct | **AVAILABLE** |
| **DateShiftProcessor** | `node.Value = shiftedDate` | `mutator.SetProperty(resource, path, newDate)` | **AVAILABLE** |
| **EncryptProcessor** | `node.Value = encrypted` | `mutator.SetProperty(resource, path, encrypted)` | **AVAILABLE** |
| **CryptoHashProcessor** | `node.Value = hash` | `mutator.SetProperty(resource, path, hash)` | **AVAILABLE** |
| **KeepProcessor** | (no mutation) | (no mutation needed) | **AVAILABLE** |
| **GeneralizeProcessor** | `node.Value = generalized` | `mutator.SetProperty(resource, path, generalized)` | **AVAILABLE** |
| **PerturbProcessor** | `node.Value = perturbed` | `mutator.SetProperty(resource, path, perturbed)` | **AVAILABLE** |
| **SubstituteProcessor** | `node.Remove(child)`, `node.Add(provider, child)`, `node.Value = x` | `mutator.DeleteProperty()`, `mutator.SetProperty(..., Append)`, `mutator.SetProperty()` | **AVAILABLE** |
| **ResourceProcessor.AddSecurityTag** | `node.Replace(provider, oldMeta, newMeta)` | `mutator.SetProperty(resource, "meta.security", tag, Append)` | **AVAILABLE** |

### 3. Performance Expectations

| Operation | Firely SDK | Ignixa SDK | Expected Impact |
|---|---|---|---|
| JSON Parse | FhirJsonNode (Newtonsoft.Json) | ResourceJsonNode (System.Text.Json) | 2-3x faster |
| FHIRPath Eval | Interpreted only | Compiled + Interpreted (80% compile rate) | 2-10x faster |
| Schema Lookup | Reflection-based POCO | Pre-compiled, O(1) lookup | Faster |
| Memory | POCO object graph | IElement (lazy) + JsonNode (mutable) | Lower |
| Mutations | ElementNode in-memory tree | JsonNode direct mutation (no copies) | Comparable |

### 4. Risk Assessment (REVISED)

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| ~~Mutable element model gap~~ | ~~HIGH~~ | ~~BLOCKING~~ | **RESOLVED** — IJsonNodeMutator + Meta<JsonNode>() |
| FHIRPath behavioral differences | MEDIUM | HIGH | Run existing functional tests against Ignixa FHIRPath engine early |
| Custom FHIRPath functions | LOW | MEDIUM | Add [FhirPathFunction] methods to Ignixa source |
| .NET 9 only constraint | LOW | MEDIUM | Project already targets net8.0+net9.0; verify Ignixa multi-target |
| Processor refactoring complexity | MEDIUM | MEDIUM | Migrate one processor at a time, validate with unit tests |
| SubstituteProcessor complexity | MEDIUM | MEDIUM | Most complex processor — migrate last, use Mutator patterns |

---

## Migration Effort Estimate (REVISED)

### By Component

| Component | Files | Effort | Notes |
|---|---|---|---|
| FHIRPath convenience extensions | 1 new file | LOW | Wrapper methods with expression caching |
| Custom FHIRPath functions | 1 new file in Ignixa | LOW | nodesByType, nodesByName as [FhirPathFunction] |
| AnonymizerEngine.cs | 1 file | MEDIUM | Switch parsing + serialization |
| Processors (8 total) | 10 files | MEDIUM | Adopt Mutator/Meta<JsonNode> pattern |
| Extensions (6 files) | 6 files | LOW | ITypedElement → IElement parameter changes |
| Visitors (2 files) | 2 files | LOW | Adapt to IElement |
| Models (4 files) | 4 files | MEDIUM | SecurityLabels → JsonObject, EmptyElement rework |
| Validation (3 files) | 3 files | LOW | Ignixa.Validation replacement |
| CLI tools | 4 files | LOW | AnonymizerEngine API changes |
| ADF pipeline | 4 files | LOW | AnonymizerEngine API changes |
| Unit tests (~25 files) | 25 files | MEDIUM | Adapt test patterns |
| Functional tests (~5 files) | 5 files | LOW | Verify behavioral equivalence |
| .csproj NuGet references | 12 files | LOW | Swap packages |
| Shared project consolidation | 6 .shproj files | MEDIUM | Optional but high-value simplification |

**Total**: ~65 files to modify, 2-3 new files to create
**Estimated effort**: 15-22 person-days (3-4 weeks)

### Recommended Implementation Order

```
1. Add Ignixa packages + create FHIRPath extensions ──── Foundation
   │  ├── Add Ignixa NuGet references alongside Firely
   │  ├── Create IElement.Select()/Predicate()/Scalar() wrappers
   │  └── Add nodesByType/nodesByName to Ignixa source
   │
2. Migrate JSON parsing (AnonymizerEngine) ──────────── Entry point
   │  ├── ResourceJsonNode.Parse() replaces FhirJsonNode.Parse()
   │  └── ResourceJsonNode.MutableNode.ToJsonString() for output
   │
3. Migrate simple processors first ──────────────────── Validate pattern
   │  ├── KeepProcessor (no mutations — trivial)
   │  ├── RedactProcessor (value = null — simple mutator call)
   │  ├── DateShiftProcessor (value = date)
   │  ├── CryptoHashProcessor (value = hash)
   │  └── EncryptProcessor (value = encrypted)
   │
4. Migrate complex processors ──────────────────────── Core work
   │  ├── GeneralizeProcessor (FHIRPath predicates)
   │  ├── PerturbProcessor (version-specific)
   │  └── SubstituteProcessor (tree manipulation — use Mutator)
   │
5. Migrate ResourceProcessor + Visitors ─────────────── Orchestration
   │  ├── AddSecurityTag → mutator.SetProperty("meta.security", ...)
   │  └── AnonymizationVisitor → IElement traversal
   │
6. Migrate Models ───────────────────────────────────── Support types
   │  ├── SecurityLabels → JsonObject factory
   │  ├── EmptyElement → ResourceJsonNode with minimal structure
   │  └── ProcessResult → IElement references
   │
7. Migrate Validation ───────────────────────────────── Final layer
   │
8. Consolidate shared projects (optional) ───────────── Architecture win
   │
9. Remove Firely SDK + Newtonsoft.Json ──────────────── Cleanup
```

---

## Alternative Investigations Worth Exploring

1. **Hybrid Approach via Interop Bridge** — Use `Ignixa.Extensions.FirelySdk5` permanently. Keep Firely for ElementNode, use Ignixa for FHIRPath/Validation/Serialization. Lower effort (~8-12 days) but retains Firely dependency.

2. **JSON-Level Migration (Mutator-Only)** — Skip IElement entirely for processors. Parse JSON to `ResourceJsonNode`, use `IJsonNodeMutator` for all mutations via FHIRPath expressions, only use `IElement` for FHIRPath evaluation. Simpler processor code but requires FHIRPath expressions for all mutation targets.

3. **Gradual Feature-by-Feature Migration** — Migrate FHIRPath first (highest performance gain), then serialization, then processors. Each step delivers standalone value and can be released independently.

---

## Verdict

### Assessment: **FEASIBLE — Full migration is viable**

The discovery of Ignixa's `IJsonNodeMutator` service and `IElement.Meta<JsonNode>()` pattern **resolves the previously identified blocking gap** (mutable element model). All 8 anonymization processors have verified migration paths using Ignixa's mutation APIs.

**Viability: 85% — HIGH confidence**

| Category | Assessment |
|---|---|
| Element mutation | **RESOLVED** — IJsonNodeMutator + Meta<JsonNode>() |
| FHIRPath evaluation | **AVAILABLE** — with custom function addition |
| JSON parsing/serialization | **AVAILABLE** — ResourceJsonNode + System.Text.Json |
| Schema/specification | **AVAILABLE** — multi-version in single package |
| Validation | **AVAILABLE** — more comprehensive than Firely |
| POCO replacement | **RESOLVED** — JsonNode construction patterns |
| Architecture simplification | **BONUS** — potential 18→8 project reduction |

**Recommended approach**: Full migration (not hybrid), following the bottom-up implementation order. The migration eliminates external SDK dependency, improves performance, simplifies architecture, and adds multi-version FHIR support.

**Key prerequisite**: Validate that `Ignixa.FhirPath` passes all existing FHIRPath-based functional tests before committing to the migration. Run the test suite with Ignixa's engine first as a proof-of-concept gate.

**Remaining risks**: Custom FHIRPath function registration (requires Ignixa source modification) and potential FHIRPath behavioral edge cases. Both are manageable with early testing.
