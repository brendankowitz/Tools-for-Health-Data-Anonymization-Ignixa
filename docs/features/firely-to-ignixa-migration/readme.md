# Feature: Firely SDK to Ignixa SDK Migration

**Status**: Investigation
**Created**: 2026-02-08
**Owner**: @brendankowitz

## Problem Statement

The FHIR anonymization toolkit currently depends on the Firely SDK (Hl7.Fhir.* packages v5.12.0) for all FHIR operations including element model navigation, FHIRPath evaluation, JSON serialization, FHIR model types, validation, and specification metadata. The Ignixa SDK provides a modern, high-performance alternative with a different architectural approach (dynamic `IElement` vs generated POCO classes). This feature explores migrating entirely off Firely SDK to reduce external dependencies, improve performance, and consolidate on a single FHIR SDK owned by the project maintainers.

## Scope

### In Scope
- Replace all `Hl7.Fhir.*` NuGet package references with Ignixa equivalents
- Migrate FHIR element model from `ElementNode`/`ITypedElement` to Ignixa `IElement`
- Migrate FHIRPath evaluation from `Hl7.FhirPath` to `Ignixa.FhirPath`
- Migrate JSON serialization from `FhirJsonNode`/`FhirJsonParser` to `Ignixa.Serialization`
- Migrate specification metadata from `PocoStructureDefinitionSummaryProvider` to `Ignixa.Specification`
- Migrate validation from `Hl7.Fhir.Validation` to `Ignixa.Validation`
- Replace `Hl7.Fhir.Model` type references (e.g., `ModelInfo`, `Meta`, `Coding`, `Resource`)
- Maintain full R4 and STU3 FHIR version support
- Maintain all 8 anonymization methods (keep, redact, dateShift, encrypt, cryptoHash, substitute, generalize, perturb)
- Maintain CLI tool and Azure Data Factory pipeline functionality
- Maintain full test suite passing

### Out of Scope
- DICOM anonymization (no Firely dependency)
- Adding new anonymization features
- Changing the anonymization configuration format
- Changing the CLI interface

## Current Dependency Surface

| Firely Namespace | Files Affected | Ignixa Equivalent |
|---|---|---|
| `Hl7.Fhir.ElementModel` | 23+ core, 40+ test | `Ignixa.Abstractions` (`IElement`) |
| `Hl7.Fhir.Model` | 20+ core, 40+ test | No direct equivalent (dynamic model) |
| `Hl7.FhirPath` | 15+ files | `Ignixa.FhirPath` |
| `Hl7.Fhir.Serialization` | 10+ files | `Ignixa.Serialization` |
| `Hl7.Fhir.Specification` | 8+ files | `Ignixa.Specification` |
| `Hl7.FhirPath.Expressions` | 3+ files | `Ignixa.FhirPath.Expressions` |
| `Hl7.Fhir.Validation` | 3+ files | `Ignixa.Validation` |
| `Hl7.Fhir.Utility` | 1+ files | `Ignixa.Serialization.Utilities` |

## Investigations

| Investigation | Status | Verdict |
|---|---|---|
| [Full Migration to Ignixa SDK](investigations/full-migration-to-ignixa-sdk.md) | In Progress | Pending |

## Decisions

_No decisions yet._
