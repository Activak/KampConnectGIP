// This is a basic Flutter widget test.
//
// To perform an interaction with a widget in your test, use the WidgetTester
// utility in the flutter_test package. For example, you can send tap and scroll
// gestures. You can also use WidgetTester to find child widgets in the widget
// tree, read text, and verify that the values of widget properties are correct.

import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/auth/auth_service.dart';
import 'package:mobile/core/widgets/app_button.dart';

import 'package:mobile/main.dart';

void main() {
  testWidgets('Welkomscherm toont de drie knoppen', (tester) async {
    await tester.pumpWidget(const MyApp(session: SessionResult.signedOut));

    expect(find.text('Ik heb een uitnodiging'), findsOneWidget);
    expect(find.text('Inloggen'), findsOneWidget);
    expect(find.text('Meedoen met een gezinscode'), findsOneWidget);
  });

  testWidgets('Uitnodiging opent het codescherm', (tester) async {
    await tester.pumpWidget(const MyApp(session: SessionResult.signedOut));

    await tester.tap(find.text('Ik heb een uitnodiging'));
    await tester.pumpAndSettle();

    expect(find.text('Vul je code in'), findsOne);
  });

  testWidgets('Doorgaan werkt pas bij 8 tekens', (tester) async {
    await tester.pumpWidget(const MyApp(session: SessionResult.signedOut));

    await tester.tap(find.text('Ik heb een uitnodiging'));
    await tester.pumpAndSettle();

    AppButton knop() =>
        tester.widget(find.widgetWithText(AppButton, 'Doorgaan'));

    // Test start state
    expect(knop().onPressed, isNull);

    // Test with 8 digits (expect isNotNull)
    await tester.enterText(find.byType(TextField), 'k7rm-4qxp');
    await tester.pump();
    expect(knop().onPressed, isNotNull);

    // Test with 5 digits (expect isNull)
    await tester.enterText(find.byType(TextField), 'k7rm-4');
    await tester.pump();
    expect(knop().onPressed, isNull);

    // Test with 9 digits (expect isNotNull)
    await tester.enterText(find.byType(TextField), 'k7rm-4KLJM');
    await tester.pump();
    expect(knop().onPressed, isNotNull);
  });
}
