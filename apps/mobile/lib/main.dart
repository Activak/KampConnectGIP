import 'package:material_ui/material_ui.dart';
import 'package:mobile/features/welcome/welcome_screen.dart';
import 'core/theme/app_colors.dart';

void main() {
  runApp(const MyApp());
}

class MyApp extends StatelessWidget {
  const MyApp({super.key});

  // This widget is the root of your application.
  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'KampConnect',
      theme: ThemeData(
        colorScheme: .fromSeed(seedColor: AppColors.brand600),
      ),
      home: const WelcomeScreen(),
    );
  }
}