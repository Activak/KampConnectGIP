import 'package:flutter_svg/svg.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/theme/app_textfield_decoration.dart';
import 'package:mobile/core/widgets/app_button.dart';
import 'package:mobile/features/family/family_api.dart' as FamilyApi;

class AddFamilyScreen extends StatefulWidget {
  const AddFamilyScreen({super.key});

  @override
  State<AddFamilyScreen> createState() => _AddFamilyScreenState();
}

class _AddFamilyScreenState extends State<AddFamilyScreen> {
  int _step = 0;
  final TextEditingController _familyNameController = TextEditingController();

  @override
  void initState() {
    super.initState();
  }

  Widget _buildInfoRow(String iconPath, String title, String subtitle) {
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 14),
      clipBehavior: Clip.antiAlias,
      decoration: BoxDecoration(),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        mainAxisAlignment: MainAxisAlignment.start,
        crossAxisAlignment: CrossAxisAlignment.center,
        spacing: 12,
        children: [
          Container(
            width: 20,
            height: 20,
            child: Stack(
              children: [
                Positioned(
                  left: 0,
                  top: 0,
                  child: Container(
                    width: 20,
                    height: 20,
                    clipBehavior: Clip.antiAlias,
                    decoration: BoxDecoration(),
                    child: SvgPicture.asset(iconPath),
                  ),
                ),
              ],
            ),
          ),
          Expanded(
            child: Container(
              clipBehavior: Clip.antiAlias,
              decoration: BoxDecoration(),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                mainAxisAlignment: MainAxisAlignment.start,
                crossAxisAlignment: CrossAxisAlignment.start,
                spacing: 1,
                children: [
                  Text(title, style: AppTextStyles.ink),
                  SizedBox(
                    width: 286,
                    child: Text(subtitle, style: AppTextStyles.ink2),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildIntro() {
    return Column(
      spacing: 16,
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Container(
          width: 72,
          height: 72,
          clipBehavior: Clip.antiAlias,
          decoration: ShapeDecoration(
            color: AppColors.accentRoseSoft,
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(24),
            ),
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            mainAxisAlignment: MainAxisAlignment.center,
            crossAxisAlignment: CrossAxisAlignment.center,
            children: [
              Container(
                width: 32,
                height: 32,
                child: Stack(
                  children: [
                    Positioned(
                      left: 0,
                      top: 0,
                      child: Container(
                        width: 32,
                        height: 32,
                        clipBehavior: Clip.antiAlias,
                        decoration: BoxDecoration(),
                        child: SvgPicture.asset(
                          'assets/icons/2-people-rose.svg',
                        ),
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
        const Text('Maak je gezin aan', style: AppTextStyles.headingLg),
        const Text(
          'Een gezin bundelt je kinderen. Je koppelt ze één keer en daarna kun je ze aan elk kamp toevoegen zonder alles opnieuw in te vullen.',
          style: AppTextStyles.bodySm,
        ),
        Container(
          width: double.infinity,
          clipBehavior: Clip.antiAlias,
          decoration: ShapeDecoration(
            color: Colors.white /* surface */,
            shape: RoundedRectangleBorder(
              side: BorderSide(
                width: 1,
                color: const Color(0xFFE5EBE2) /* line */,
              ),
              borderRadius: BorderRadius.circular(22),
            ),
          ),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            mainAxisAlignment: MainAxisAlignment.start,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              _buildInfoRow(
                'assets/icons/person-green.svg',
                'Jij beheert het gezin',
                'Je kunt later een tweede ouder toevoegen',
              ),
              _buildInfoRow(
                'assets/icons/protect-green.svg',
                'Kinderen joinen met een code',
                'Of ze scannen de QR op jouw telefoon',
              ),
              _buildInfoRow(
                'assets/icons/protect-green.svg',
                'Jij keurt elk kind goed',
                'Niemand komt in het gezin zonder jouw ja',
              ),
            ],
          ),
        ),
        const Spacer(),
        AppButton(
          label: 'Maak gezin aan',
          primary: true,
          onPressed: () {
            _step++;
            setState(() {});
          },
        ),
        AppButton(
          label: 'Ik heb al een gezinscode gekregen',
          primary: false,
          background: false,
          onPressed: () {},
        ),
      ],
    );
  }

  Widget _buildNameStep() {
    return Column(
      spacing: 18,
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text('Hoe heet jullie gezin?', style: AppTextStyles.headingLg),
        Text(
          'Deze naam zien animatoren bij berichten over je kinderen.',
          style: AppTextStyles.ink2,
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
              Text('Gezinsnaam', style: AppTextStyles.ink),
              TextField(
                decoration: AppTextFieldDecoration.defaultDecoration,
                controller: _familyNameController,
              ),
            ],
          ),
        ),
        const Spacer(),
        AppButton(
          label: 'Gezin aanmaken',
          primary: true,
          onPressed: () {
            try {
              final bool valid = _familyNameController.text.isNotEmpty;
              if (valid) {
                _step++;
                FamilyApi.createFamily(_familyNameController.text);
                setState(() {});
              } else {
                ScaffoldMessenger.of(context).showSnackBar(
                  SnackBar(content: Text('Gezinsnaam mag niet leeg zijn')),
                );
              }
            } catch (e) {
              print('Error creating family: $e');
            }
          },
        ),
      ],
    );
  }

  Widget _buildSuccessStep() {
    return Column(
      spacing: 18,
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text('Gezin aangemaakt', style: AppTextStyles.headingLg),
        Text('Het gezin is succesvol aangemaakt.', style: AppTextStyles.ink2),
        const Spacer(),
        AppButton(
          label: 'Verder',
          primary: true,
          onPressed: () {
            _step = 3;
            setState(() {});
          },
        ),
      ],
    );
  }

  Widget _buildCodeStep() {
    return Column(
      spacing: 18,
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text('Gezinscode', style: AppTextStyles.headingLg),
        Text(
          'Voer de gezinscode in die je hebt ontvangen.',
          style: AppTextStyles.ink2,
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
              Text('Gezinscode', style: AppTextStyles.ink),
              TextField(decoration: AppTextFieldDecoration.defaultDecoration),
            ],
          ),
        ),
        const Spacer(),
        AppButton(
          label: 'Gezin toevoegen',
          primary: true,
          onPressed: () {
            _step = 2;
            setState(() {});
          },
        ),
      ],
    );
  }

  @override
  Widget build(BuildContext context) {
    Widget buildBody() {
      switch (_step) {
        case 0:
          return _buildIntro();
        case 1:
          return _buildNameStep();
        case 2:
          return _buildSuccessStep();
        case 3:
          return _buildCodeStep();
        default:
          return _buildIntro();
      }
    }

    void onPopInvokedWithResult(bool didPop, Object? result) {
      if (_step > 0) {
        _step--;
        setState(() {});
      }
    }

    return PopScope(
      canPop: _step == 0 ? true : false,
      onPopInvokedWithResult: onPopInvokedWithResult,
      child: Scaffold(
        backgroundColor: AppColors.bg,
        appBar: AppBar(backgroundColor: AppColors.bg),
        body: SafeArea(
          child: Padding(
            padding: const EdgeInsets.fromLTRB(24, 24, 24, 34),
            child: buildBody(),
          ),
        ),
      ),
    );
  }
}
