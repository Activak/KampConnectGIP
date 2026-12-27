// This is a basic Flutter widget test.
//
// To perform an interaction with a widget in your test, use the WidgetTester
// utility in the flutter_test package. For example, you can send tap and scroll
// gestures. You can also use WidgetTester to find child widgets in the widget
// tree, read text, and verify that the values of widget properties are correct.

import 'package:flutter_test/flutter_test.dart';

import 'package:mobile/main.dart';

void main() {
  testWidgets('Welkomscherm toont de drie knoppen', (tester) async {
  await tester.pumpWidget(const MyApp());

  expect(find.text('Ik heb een uitnodiging'), findsOneWidget);
  expect(find.text('Inloggen'), findsOneWidget);
  expect(find.text('Meedoen met een gezinscode'), findsOneWidget);
});
}
