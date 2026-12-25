# ElmaDesk

![Platform](https://img.shields.io/badge/Windows-EXE-0078D4?logo=windows&logoColor=white) [![Release](https://img.shields.io/github/v/release/yusufkenanalp2025-design/ElmaDesk?color=blue)](https://github.com/yusufkenanalp2025-design/ElmaDesk/releases/latest) [![Downloads](https://img.shields.io/github/downloads/yusufkenanalp2025-design/ElmaDesk/total?color=brightgreen)](https://github.com/yusufkenanalp2025-design/ElmaDesk/releases/latest) [![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

> Windows masaüstü için C# / WPF ile geliştirilmiş macOS tarzı modern, hafif ve özelleştirilebilir uygulama sabitleme (dock) ve masaüstü deneyimi aracı.
>
> *Modern, lightweight macOS-style desktop dock and workspace enhancement tool for Windows built with C# / WPF.*

---

## Tek Tıkla İndir / Direct Download

| Dosya / File | Boyut / Size | İndirme / Download |
|---|---|---|
| `elmadesk.exe` | 4.3 MB | **[İndir / Download](https://github.com/yusufkenanalp2025-design/ElmaDesk/releases/latest/download/elmadesk.exe)** |

Tüm sürümler ve SHA-256 doğrulama özetleri için **[Releases (v1.0.0)](https://github.com/yusufkenanalp2025-design/ElmaDesk/releases/latest)** sayfasını ziyaret edebilirsiniz.

---

## Özellikler (TR)

- Sabitlenebilir uygulama kısayolları ve canlı çalışan pencere takibi
- Akıcı WPF animasyonları, bulanıklık ve gölge efektleri
- JSON tabanlı kalıcı ayarlar ve düşük bellek tüketimi
- Tek çalıştırılabilir dosya (`elmadesk.exe`) — kurulum gerektirmez (portable)

## Features (EN)

- Pinned application shortcuts with live running process tracking
- Smooth WPF animations, drop shadows, and modern visual effects
- Persistent JSON settings with low memory footprint
- Single portable executable (`elmadesk.exe`) — no installer needed

---

## Kurulum (TR)

1. Yukarıdaki bağlantıdan `.exe` dosyasını bilgisayarınıza indirin (portable / kurulum gerektirmez).
2. Windows SmartScreen uyarısı çıkarsa **Ek bilgi → Yine de çalıştır** seçeneğine tıklayın.

## Installation (EN)

1. Download the `.exe` file above (portable, no installer required).
2. If Windows SmartScreen appears, click **More info → Run anyway**.

## Kaynak Koddan Derleme / Build from Source

```powershell
# Windows .NET Framework 4.x csc.exe ile tek dosyadan derlenebilir (WPF referansları ile)
# Source file: src\ElmaDesk.cs
```

> **Güvenlik Notu / Security Note:** Hiçbir özel imza anahtarı (`.keystore` / `.jks`) veya parola bu depoda saklanmaz. / No private signing keys or passwords are stored in this repository.

---

## Lisans / License

[MIT License](LICENSE) — © 2026 [Yusuf Kenan Alp](https://github.com/yusufkenanalp2025-design)
