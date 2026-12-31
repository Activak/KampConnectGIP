import 'package:material_ui/material_ui.dart';

/// Alle kleuren van de app op één plek, zodat ze overal hetzelfde zijn.
abstract final class AppColors {
  /// Kleur voor achtergronden
  static const Color bg = Color(0xFFF6F8F5);

  /// Kleur voor titels
  static const Color ink = Color(0xFF1B231F);

  /// Kleur voor ondertitels
  static const Color ink2 = Color(0xFF525C56);

  /// Kleur voor lijnen
  static const Color line = Color(0xFFE5EBE2);

  /// Kleur voor lijnen 2
  static const Color line2 = Color(0xFFD6DCD4);

  /// Achtergrond van zachte (secundaire) knoppen.
  static const Color brand50 = Color(0xFFEEF6F1);

  /// Hoofdkleur van KampConnect: logo en primaire knoppen.
  static const Color brand600 = Color(0xFF2F7A5C);

  /// Tekst op zachte knoppen.
  static const Color brand700 = Color(0xFF27634B);

  /// Zacht roze
  static const Color accentRoseSoft = Color(0xFFF6DADD);

  /// Lucht blauw
  static const Color accentBlueSky = Color(0xFF5FA8D8);

  /// Kleuren lijst voor accentkleuren
  static const List<Color> accentColors = [
    brand600,
    accentRoseSoft,
    accentBlueSky,
  ];
}
