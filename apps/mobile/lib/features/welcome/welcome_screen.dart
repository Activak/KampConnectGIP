import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/widgets/app_button.dart';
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
                style: AppTextStyles.headingLg
              ),
              const Text(
                "Alles van je kamp op één plek: berichten, programma en foto's.",
                textAlign: TextAlign.center,
                style: AppTextStyles.bodySm
              ),
              const Spacer(),
              Column(
                spacing: 10,
                children: [
                  AppButton(label: 'Ik heb een uitnodiging', primary: true, onPressed: () {}),
                  AppButton(label: 'Inloggen', onPressed: () {}),
                ],
              ),
              const Row(
                spacing: 12,
                children: [
                  Expanded(child: Divider(color: AppColors.line2, height: 1),),
                  Text(
                    'Ga je zelf mee op kamp?',
                    style: AppTextStyles.caption
                  ),
                  Expanded(child: Divider(color: AppColors.line2, height: 1),)
                ]
              ),
              AppButton(label: 'Meedoen met een gezinscode', onPressed: () {})
            ],
          ),
        ),
      ),
    );
  }
}