import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/theme/app_textfield_decoration.dart';
import 'package:mobile/core/widgets/app_button.dart';
import 'package:mobile/core/widgets/birthdate_picker.dart';
import 'package:mobile/core/widgets/labeled_text_field.dart';
import 'package:mobile/features/invite/choose_child_screen.dart';
import 'package:mobile/features/user/user_api.dart';
import 'package:mobile/features/user/user_create.dart';
import 'package:phone_form_field/phone_form_field.dart';

class UserOnboardingScreen extends StatefulWidget {
  const UserOnboardingScreen({
    super.key,
    required this.inviteCode,
    required this.campName,
  });
  final String inviteCode;
  final String campName;
  @override
  State<UserOnboardingScreen> createState() => _UserOnboardingScreenState();
}

class _UserOnboardingScreenState extends State<UserOnboardingScreen> {
  final TextEditingController firstNameController = TextEditingController();
  final TextEditingController lastNameController = TextEditingController();
  final PhoneController phoneNumberController = PhoneController(
    initialValue: PhoneNumber(isoCode: IsoCode.BE, nsn: ''),
  );

  @override
  void dispose() {
    firstNameController.dispose();
    lastNameController.dispose();
    phoneNumberController.dispose();
    super.dispose();
  }

  /// Gekozen geboortedatum; null zolang er niets gekozen is.
  DateTime? _birthDate;

  /// Zet een datum om naar yyyy-MM-dd, het formaat dat de backend verwacht.
  String _formatIsoDate(DateTime? date) =>
      date == null ? '' : date.toIso8601String().split('T').first;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.bg,
      appBar: AppBar(backgroundColor: AppColors.bg),
      body: SafeArea(
        child: Column(
          children: [
            Expanded(
              child: SingleChildScrollView(
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(24, 24, 24, 34),
                  child: Column(
                    spacing: 20,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('Je gegevens', style: AppTextStyles.headingLg),
                      Text(
                        'Je login is klaar. Vul hieronder je gegevens in om verder te gaan.',
                        style: AppTextStyles.bodySm,
                      ),
                      Container(
                        width: double.infinity,
                        clipBehavior: Clip.antiAlias,
                        decoration: BoxDecoration(),
                        child: Row(
                          mainAxisSize: MainAxisSize.min,
                          mainAxisAlignment: MainAxisAlignment.start,
                          crossAxisAlignment: CrossAxisAlignment.start,
                          spacing: 10,
                          children: [
                            Expanded(
                              child: buildTextField(
                                label: 'Voornaam',
                                controller: firstNameController,
                                automaticCapitalization: true,
                              ),
                            ),
                            Expanded(
                              child: buildTextField(
                                label: 'Achternaam',
                                controller: lastNameController,
                                automaticCapitalization: true,
                              ),
                            ),
                          ],
                        ),
                      ),
                      BirthdatePicker(
                        value: _birthDate,
                        onChanged: (date) => setState(() => _birthDate = date),
                      ),
                      Container(
                        width: double.infinity,
                        clipBehavior: Clip.antiAlias,
                        decoration: BoxDecoration(),
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          mainAxisAlignment: MainAxisAlignment.start,
                          crossAxisAlignment: CrossAxisAlignment.start,
                          spacing: 6,
                          children: [
                            Text('Telefoonnummer', style: AppTextStyles.ink),
                            PhoneFormField(
                              controller: phoneNumberController,
                              decoration: AppTextFieldDecoration
                                  .defaultDecoration
                                  .copyWith(hintText: '470 12 34 56'),
                            ),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(24, 24, 24, 34),
              child: AppButton(
                label: 'Doorgaan',
                primary: true,
                onPressed: () async {
                  try {
                    final response = await createUser(
                      UserCreate(
                        firstName: firstNameController.text,
                        lastName: lastNameController.text,
                        dateOfBirth: _formatIsoDate(_birthDate),
                        preferredLanguage: 'NL',
                        phoneNumber: phoneNumberController.value.international,
                      ),
                    );

                    // Scherm kan intussen gesloten zijn tijdens de API-call.
                    if (!context.mounted) return;

                    if (response) {
                      Navigator.of(context).push(
                        MaterialPageRoute(
                          builder: (context) => ChooseChildScreen(
                            code: widget.inviteCode,
                            campName: widget.campName,
                          ), // Replace with your next screen
                        ),
                      );
                    }
                  } catch (e) {
                    // Handle exception
                    debugPrint('Failed to create user: Error: $e');
                    if (!context.mounted) return;
                    ScaffoldMessenger.of(context).showSnackBar(
                      SnackBar(content: Text('Failed to create user: $e')),
                    );
                  }
                },
              ),
            ),
          ],
        ),
      ),
    );
  }
}
