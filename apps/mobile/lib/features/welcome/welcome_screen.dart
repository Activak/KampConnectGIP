import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/widgets/app_button.dart';
import 'package:mobile/core/widgets/labeled_divider.dart';
import 'package:mobile/features/invite/invite_code_screen.dart';
import 'package:mobile/features/home/home_screen.dart';
import '../../core/auth/auth_service.dart';
import '../../core/theme/app_colors.dart';
import '../../core/theme/app_text_styles.dart';

class WelcomeScreen extends StatelessWidget {
  const WelcomeScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.bg,
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(24, 24, 24, 34),
          child: Column(
            spacing: 16,
            children: [
              const Spacer(),
              Image.asset(
                'assets/images/logo_wide.png',
                width: 248,
                height: 80,
                semanticLabel: 'KampConnect',
              ),
              const Text(
                "Welkom bij KampConnect",
                textAlign: TextAlign.center,
                style: AppTextStyles.headingLg,
              ),
              const Text(
                "Alles van je kamp op één plek: berichten, programma en foto's.",
                textAlign: TextAlign.center,
                style: AppTextStyles.bodySm,
              ),
              const Spacer(),
              Column(
                spacing: 10,
                children: [
                  AppButton(
                    label: 'Ik heb een uitnodiging',
                    primary: true,
                    onPressed: () => Navigator.of(context).push(
                      MaterialPageRoute(
                        builder: (context) => const InviteCodeScreen(),
                      ),
                    ),
                  ),
                  AppButton(
                    label: 'Inloggen',
                    onPressed: () async {
                      final result = await authService.login();
                      if (result && context.mounted) {
                        Navigator.of(context).pushReplacement(
                          MaterialPageRoute(
                            builder: (context) => const HomeScreen(),
                          ),
                        );
                      } else {
                        if (context.mounted) {
                          ScaffoldMessenger.of(context).showSnackBar(
                            const SnackBar(
                              content: Text(
                                'Inloggen mislukt. Probeer het opnieuw.',
                              ),
                            ),
                          );
                        } else {
                          debugPrint(
                            'Inloggen mislukt en context niet gemount.',
                          );
                        }
                      }
                    },
                  ),
                ],
              ),
              LabeledDivider(label: 'ga je zelf mee op kamp?'),
              AppButton(label: 'Meedoen met een gezinscode', onPressed: () {}),
            ],
          ),
        ),
      ),
    );
  }
}
