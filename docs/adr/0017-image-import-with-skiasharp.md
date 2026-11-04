# 0017. Image import with SkiaSharp

- Status: Accepted
- Date: 2026-11-04

## Context

Club logos and player photos are stored in the database as PNG or JPEG (`Image`, `ImageFormat`).
Large images are downscaled on import, but only moderately, so they do not pixelate on large
displays such as a lane result display (Q46). Photos from mobile phones are often large, rotated
by an EXIF orientation flag and contain metadata (e.g. GPS coordinates). The number of
dependencies should stay small.

Avalonia's `Bitmap` can decode and scale images but only encodes PNG and ignores the EXIF
orientation. Avalonia renders with SkiaSharp, which is already part of the app as a transitive
dependency (3.119.4 with Avalonia 12.1.3).

## Decision

- Images are imported with **SkiaSharp**, referenced directly by the desktop project with the
  same version that Avalonia uses (the version in `Directory.Packages.props` is updated together
  with Avalonia). No further imaging library.
- Accepted input: every format SkiaSharp decodes (PNG, JPEG, BMP, GIF, WebP, …); files larger than
  50 MB are refused before decoding.
- The EXIF orientation is applied, then the image is downscaled so that its longer edge is at most
  **1024 px** (aspect ratio kept, high-quality sampling); smaller images are never enlarged.
- Every image is **re-encoded**, which also drops all metadata: club logos as **PNG** (keeps
  transparency and sharp edges), player photos as **JPEG** with quality 85.
- No cropping in M4.
- Unreadable files give a `ValidationError` code shown to the user (ADR-0011).

## Consequences

- No new package in the dependency tree; the native Skia libraries are shipped anyway.
- The SkiaSharp version must follow Avalonia's; a mismatch shows up as a package downgrade
  error or a native library conflict when updating Avalonia.
- Stored images are small (typically below 300 KB) and free of personal metadata.
