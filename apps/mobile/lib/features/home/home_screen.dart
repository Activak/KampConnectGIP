import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/auth/auth_service.dart';
import '../welcome/welcome_screen.dart';
import 'package:mobile/core/widgets/app_button.dart';

import '../../core/theme/app_text_styles.dart';

class HomeScreen extends StatelessWidget {
  const HomeScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SafeArea(
        child: Container(
          color: AppColors.bg,
          child: Padding(
            padding: const EdgeInsets.fromLTRB(24, 24, 24, 34),
            child: Column(
              spacing: 20,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text(
                  'Welkom, je bent ingelogd!',
                  style: AppTextStyles.headingLg,
                ),
                AppButton(
                  label: 'Uitloggen',
                  primary: true,
                  onPressed: () async {
                    await authService.logout();

                    if (!context.mounted) return;

                    Navigator.of(context).pushReplacement(
                      MaterialPageRoute(
                        builder: (context) => const WelcomeScreen(),
                      ),
                    );
                  },
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
