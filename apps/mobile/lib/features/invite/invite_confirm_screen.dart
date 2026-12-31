import 'package:flutter/widgets.dart';
import 'package:flutter_svg/flutter_svg.dart';
import 'package:mobile/features/user/user_onboarding_screen.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/auth/auth_service.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/utils/format_period.dart';
import 'package:mobile/core/widgets/app_button.dart';
import 'package:mobile/features/user/user_api.dart';
import 'package:mobile/features/invite/choose_child_screen.dart';
import 'package:mobile/features/invite/invite_preview.dart';

class InviteConfirmScreen extends StatelessWidget {
  const InviteConfirmScreen({
    super.key,
    required this.preview,
    required this.code,
  });

  final InvitePreview preview;
  final String code;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.bg,
      appBar: AppBar(backgroundColor: AppColors.bg),
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(24, 24, 24, 34),
          child: Column(
            spacing: 20,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const Text('Je bent uitgenodigd', style: AppTextStyles.headingLg),
              const Text(
                'Bekijk of dit het juiste kamp is. Daarna log je in om in te schrijven.',
                style: AppTextStyles.bodySm,
              ),
              Container(
                padding: const EdgeInsets.all(22),
                decoration: BoxDecoration(
                  color: Colors.white,
                  borderRadius: BorderRadius.circular(22),
                  border: Border.all(color: AppColors.line),
                ),
                child: Row(
                  spacing: 12,
                  children: [
                    Container(
                      height: 48,
                      width: 48,
                      alignment: Alignment.center,
                      decoration: BoxDecoration(
                        color: AppColors.brand50,
                        borderRadius: BorderRadius.circular(16),
                      ),
                      child: SvgPicture.asset('assets/icons/tent-24.svg'),
                    ),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        spacing: 2,
                        children: [
                          Text(
                            preview.campName,
                            style: AppTextStyles.bodySemiBold,
                          ),
                          Text(
                            formatPeriod(preview.startDate, preview.endDate),
                            style: AppTextStyles.caption,
                          ),
                          if (preview.location != null)
                            Text(
                              preview.location!,
                              style: AppTextStyles.caption,
                            ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
              const Spacer(),
              AppButton(
                label: 'Doorgaan met inschrijven',
                primary: true,
                onPressed: () async {
                  final ok = await authService.login();

                  if (!context.mounted) return;

                  if (!ok) {
                    ScaffoldMessenger.of(
                      context,
                    ).showSnackBar(SnackBar(content: Text('Inloggen mislukt')));
                    return;
                  }
                  final exists = await userExists();
                  if (!exists) {
                    Navigator.of(context).push(
                      MaterialPageRoute(
                        builder: (context) => UserOnboardingScreen(
                          inviteCode: code,
                          campName: preview.campName,
                        ),
                      ),
                    );
                    return;
                  }

                  Navigator.of(context).push(
                    MaterialPageRoute(
                      builder: (context) => ChooseChildScreen(
                        code: code,
                        campName: preview.campName,
                      ),
                    ),
                  );
                },
              ),
            ],
          ),
        ),
      ),
    );
  }
}
