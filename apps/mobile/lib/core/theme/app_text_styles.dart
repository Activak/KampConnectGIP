import 'package:material_ui/material_ui.dart';
import 'app_colors.dart';

abstract final class AppTextStyles {
  /// Grote titel bovenaan een scherm
  static const TextStyle headingLg = TextStyle(
    fontFamily: 'BricolageGrotesque',
    fontSize: 30,
    fontWeight: FontWeight.w700,
    height: 1.05,
    letterSpacing: -0.3,
    color: AppColors.ink,
  );

  /// Ondertitels
  static const TextStyle bodySm = TextStyle(
    fontFamily: 'PlusJakartaSans',
    fontSize: 14,
    fontWeight: FontWeight.w400,
    height: 1.4,
    color: AppColors.ink2,
  );

  /// Body
  static const TextStyle bodyLg = TextStyle(
    fontFamily: 'PlusJakartaSans',
    fontSize: 20,
    fontWeight: FontWeight.w600,
    height: 1.4,
    color: AppColors.ink,
  );

  /// Body semi bold
  static const TextStyle bodySemiBold = TextStyle(
    fontFamily: 'PlusJakartaSans',
    fontSize: 16,
    fontWeight: FontWeight.w600,
    height: 1.35,
    color: AppColors.ink,
  );

  /// Knoppen op het scherm
  static const TextStyle button = TextStyle(
    fontFamily: 'PlusJakartaSans',
    fontSize: 14,
    fontWeight: FontWeight.w600,
    height: 1.4,
  );

  /// Kleine teksten
  static const TextStyle caption = TextStyle(
    fontFamily: 'PlusJakartaSans',
    fontSize: 12,
    fontWeight: FontWeight.w500,
    height: 1.4,
    color: AppColors.ink2,
  );

  /// Ink kleur voor teksten
  static const TextStyle ink = TextStyle(
    color: const Color(0xFF1B231F) /* ink */,
    fontSize: 14,
    fontFamily: 'PlusJakartaSans',
    fontWeight: FontWeight.w600,
    height: 1.40,
  );

  /// Ink-2 kleur voor teksten
  static const TextStyle ink2 = TextStyle(
    color: const Color(0xFF525C56) /* ink-2 */,
    fontSize: 12,
    fontFamily: 'PlusJakartaSans',
    fontWeight: FontWeight.w500,
    height: 1.40,
  );
}
