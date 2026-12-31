import 'package:material_ui/material_ui.dart';
import 'package:phone_form_field/phone_form_field.dart';
import 'core/auth/auth_service.dart';
//import 'features/home/home_screen.dart';
import 'package:mobile/features/welcome/welcome_screen.dart';
import 'core/theme/app_colors.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  final SessionResult session = await authService.tryRestoreSession();
  runApp(MyApp(session: session));
}

class MyApp extends StatelessWidget {
  const MyApp({super.key, required this.session});

  final SessionResult session;

  // This widget is the root of your application.
  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'KampConnect',
      // Vertalingen voor Material, Cupertino (datumwiel) en de landenlijst
      // van phone_form_field. Zonder vaste locale volgt de app de toesteltaal;
      // een niet-ondersteunde taal valt terug op de eerste uit de lijst.
      localizationsDelegates: PhoneFieldLocalization.delegates.toList(),
      supportedLocales: const [Locale('nl'), Locale('fr'), Locale('en')],
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: AppColors.brand600),
      ),
      home: switch (session) {
        SessionResult.restored => const WelcomeScreen(),
        SessionResult.signedOut => const WelcomeScreen(),
        SessionResult.offline => const WelcomeScreen(),
      },
    );
  }
}
