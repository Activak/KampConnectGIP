import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/widgets/app_button.dart';
import 'package:mobile/core/widgets/birthdate_picker.dart';
import 'package:mobile/core/widgets/labeled_text_field.dart';
import 'package:mobile/features/family/family_api.dart';

class AddChildScreen extends StatefulWidget {
  const AddChildScreen({
    super.key,
    required this.isChild,
    required this.familyId,
  });

  final bool isChild;
  final String familyId;

  @override
  State<AddChildScreen> createState() => _AddChildScreenState();
}

class _AddChildScreenState extends State<AddChildScreen> {
  final TextEditingController _firstNameController = TextEditingController();
  final TextEditingController _lastNameController = TextEditingController();

  /// Gekozen geboortedatum van het kind; null zolang er niets gekozen is.
  DateTime? _birthDate;

  @override
  void dispose() {
    _firstNameController.dispose();
    _lastNameController.dispose();
    super.dispose();
  }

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
                    spacing: 18,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text(
                        'Kind toevoegen',
                        style: AppTextStyles.headingLg,
                      ),
                      const Text(
                        'Vul hier de gegevens van het kind in',
                        style: AppTextStyles.ink2,
                      ),
                      Column(
                        spacing: 14,
                        children: [
                          buildTextField(
                            label: widget.isChild ? 'Je Voornaam' : 'Voornaam',
                            controller: _firstNameController,
                            automaticCapitalization: true,
                          ),
                          buildTextField(
                            label: widget.isChild
                                ? 'Je Achternaam'
                                : 'Achternaam',
                            controller: _lastNameController,
                            automaticCapitalization: true,
                          ),
                          BirthdatePicker(
                            label: widget.isChild
                                ? 'Je geboortedatum'
                                : 'Geboortedatum',
                            value: _birthDate,
                            // Kinderen: wiel start 10 jaar terug i.p.v. 30.
                            initialDate: DateTime(DateTime.now().year - 10),
                            onChanged: (date) =>
                                setState(() => _birthDate = date),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(24, 24, 24, 34),
              child: AppButton(
                label: 'Opslaan',
                primary: true,
                onPressed: () async {
                  try {
                    final firstName = _firstNameController.text;
                    final lastName = _lastNameController.text;
                    final birthDate = _birthDate;
        
                    if (firstName.isEmpty ||
                        lastName.isEmpty ||
                        birthDate == null) {
                      ScaffoldMessenger.of(context).showSnackBar(
                        const SnackBar(content: Text('Alle velden zijn verplicht')),
                      );
                      return;
                    }
        
                    final response = await addChild(
                      widget.familyId,
                      firstName,
                      lastName,
                      birthDate,
                    );
        
                    if (!context.mounted) return;
        
                    if (!response) {
                      ScaffoldMessenger.of(context).showSnackBar(
                        const SnackBar(content: Text('Failed to add child')),
                      );
                      throw Exception('Failed to add child');
                    }
                    ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(content: Text('Child added successfully')),
                    );
                    Navigator.of(context).pop();
                    // Add your logic to save the child here
                  } catch (e) {
                    debugPrint('Failed to add child: Error: $e');
                    if (!context.mounted) return;
                    ScaffoldMessenger.of(context).showSnackBar(
                      SnackBar(content: Text('Failed to add child: $e')),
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
