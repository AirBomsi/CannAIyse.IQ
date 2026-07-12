# CannAIyse.IQ

**The Intelligent Cannabis Cultivation Assistant**

A privacy-first, local-first .NET 9 Avalonia desktop application that acts as your long-term "Grow Buddy".

## Core Features
- **High-Accuracy Image Analysis**: Trichome detection (milky/amber ratios), gender identification, yield estimation, plant health
- **Persistent Memory**: Remembers your grows across weeks/months, gives contextual advice and reminders
- **CannaBible**: Local-first knowledge base with probabilistic multi-criteria matching
- **Live Camera + Voice Mode** (planned)
- **Privacy by Design**: 100% local by default, optional anonymized cloud features with explicit consent

## Tech Stack
- **UI**: Avalonia UI + MVVM (CommunityToolkit.Mvvm)
- **Analysis**: Hybrid (local ONNX + privacy-preserving MCP/proxy to powerful models)
- **Data**: Local SQLite + DPAPI encryption, optional Supabase MCP
- **AI**: QwenCloud for development, local models for runtime, background agent for continuous improvement

## Project Status
Clean migration from previous CannAlyse codebase. MCP "analysis" and persistent background agent are foundational.

**Repository**: https://github.com/YOURUSERNAME/CannAIyse.IQ (update after push)

## Development
- Always start with `@plan` in OpenCode
- Follow strict plan → build workflow
- Use the `dotnet` skill for conventions

Made with precision for responsible cultivation.

---
*CannAIyse.IQ – Intelligence for your grow.*