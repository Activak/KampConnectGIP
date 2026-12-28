import 'package:flutter_test/flutter_test.dart';
import 'package:mobile/core/utils/format_period.dart';

void main() {
  group('formatPeriod', () {
    test('zelfde maand: maand en jaar één keer', () {
      expect(
        formatPeriod(DateTime(2026, 7, 5), DateTime(2026, 7, 12)),
        '5 – 12 juli 2026',
      );
    });

    test('twee maanden in hetzelfde jaar: jaar één keer', () {
      expect(
        formatPeriod(DateTime(2026, 6, 28), DateTime(2026, 7, 3)),
        '28 juni – 3 juli 2026',
      );
    });

    test('over de jaargrens: beide jaren', () {
      expect(
        formatPeriod(DateTime(2026, 12, 28), DateTime(2027, 1, 3)),
        '28 december 2026 – 3 januari 2027',
      );
    });
  });
}
