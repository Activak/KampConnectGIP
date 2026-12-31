import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';

abstract final class AppTextFieldDecoration {
  static InputDecoration defaultDecoration = InputDecoration(
    filled: true,
    fillColor: Colors.white,
    enabledBorder: OutlineInputBorder(
      borderRadius: BorderRadius.circular(16),
      borderSide: BorderSide.none,
    ),
    focusedBorder: OutlineInputBorder(
      borderRadius: BorderRadius.circular(16),
      gapPadding: 4,
      borderSide: BorderSide(color: AppColors.brand600),
    ),
    contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 16),
  );
}
