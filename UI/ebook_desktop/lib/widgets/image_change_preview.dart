import 'dart:io';

import 'package:flutter/material.dart';

import 'auth_image.dart';

// Prikazuje trenutnu sliku (sa servera) i, nakon odabira fajla, novu sliku prije spremanja.
class ImageChangePreview extends StatelessWidget {
  const ImageChangePreview({super.key, required this.currentUrl, required this.newPath});

  final String? currentUrl;
  final String? newPath;

  static const double _width = 110;
  static const double _height = 150;

  @override
  Widget build(BuildContext context) {
    if (currentUrl == null && newPath == null) {
      return const SizedBox.shrink();
    }

    return Padding(
      padding: const EdgeInsets.only(top: 12),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (currentUrl != null)
            _Labeled(
              label: 'Trenutna slika',
              child: AuthImage(url: currentUrl, width: _width, height: _height, fit: BoxFit.contain),
            ),
          if (currentUrl != null && newPath != null) const SizedBox(width: 24),
          if (newPath != null)
            _Labeled(
              label: 'Nova slika',
              child: Image.file(File(newPath!), width: _width, height: _height, fit: BoxFit.contain),
            ),
        ],
      ),
    );
  }
}

class _Labeled extends StatelessWidget {
  const _Labeled({required this.label, required this.child});

  final String label;
  final Widget child;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(label, style: Theme.of(context).textTheme.labelMedium),
        const SizedBox(height: 4),
        child,
      ],
    );
  }
}
