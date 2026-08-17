# 🛡️ SysMask - Zero-Trace File Disguiser & Obfuscator

<p align="center">
  <img src="icon.ico" width="96" height="96" alt="SysMask Logo" />
</p>

<p align="center">
  <strong>A lightweight, ultra-secure, zero-trace file and video camouflage tool for Windows.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-9.0-purple.svg" alt=".NET 9.0" />
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-blue.svg" alt="Platform" />
  <img src="https://img.shields.io/badge/Architecture-x64-informational.svg" alt="Architecture" />
  <img src="https://img.shields.io/badge/License-MIT-green.svg" alt="License" />
</p>

---

## 📖 Overview

**SysMask** is a modern Windows desktop utility that scrambles and camouflages sensitive media and files inside selected directories. Unlike traditional folder lockers that lock permissions or leave detectable footprints, SysMask employs a **Zero-Trace Reversible Transformation** architecture:

- Renames and encodes file names using safe Base64.
- Disguises file extensions to harmless system types (`.sys`, `.dll`, `.dat`).
- Strips media thumbnails and blocks standard media players from opening them.
- Restores original filenames and extensions cleanly with a single click.

---

## ✨ Features

- 🎭 **Smart System Disguise**: Converts videos (`.mp4`, `.mkv`, `.avi`, `.mov`, `.flv`, etc.) into realistic system files.
- ⚡ **Zero-Trace Architecture**: No external database required; restoration is 100% reversible.
- 🔄 **Recursive Subfolder Scanning**: Processes nested subdirectories automatically with incremental skipping of already disguised files.
- 🔐 **Dual Security Layer**:
  - Master Password (PBKDF2 SHA-256 with 100,000 iterations and 16-byte salt).
  - Interactive 3x3 Pattern Lock Canvas.
- 🎨 **Modern Dark Aesthetics**: Figma/VS Code inspired UI with micro-animations, glowing aura indicators, and card shake feedback.
- 🛠️ **In-App Settings Drawer**: Seamless slide-out configuration panel for extension selection and authentication methods.
- 📦 **Automated Build & Inno Setup**: Ready-to-use scripts to build releases and compile native Windows installers.

---

## ⚙️ Prerequisites

- **OS**: Windows 10 (version 1809+) or Windows 11 (64-bit)
- **Runtime**: [.NET 9.0 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0)

---

## 🚀 Getting Started

### Clone the Repository
```bash
git clone https://github.com/samadbfoxpro/Sysmask.git
cd Sysmask
```

### Build from Source
```bash
dotnet build -c Release
```

### Generate Release & Installer
- Run `BuildRelease.bat` to compile the standalone Release binaries.
- Run `BuildInstaller.bat` to compile the native Windows Setup installer (`SysMask_Setup_v1.0.exe`).

---

## 👨‍💻 Author

- **Developer**: [Samad.R](https://github.com/samadbfoxpro)
- **Repository**: [github.com/samadbfoxpro/Sysmask](https://github.com/samadbfoxpro/Sysmask)

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).
