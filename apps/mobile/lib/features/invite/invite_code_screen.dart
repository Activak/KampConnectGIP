import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/widgets/app_button.dart';
import 'package:mobile/core/widgets/code_boxes.dart';
import 'package:mobile/core/widgets/labeled_divider.dart';

class InviteCodeScreen extends StatefulWidget {
  const InviteCodeScreen({super.key});

  @override
  State<InviteCodeScreen> createState() => _InviteCodeScreenState();
}

class _InviteCodeScreenState extends State<InviteCodeScreen> {
  String _code = '';

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.bg,
      appBar: AppBar(backgroundColor: AppColors.bg,),
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(24, 24, 24, 34),
          child: Column(
            spacing: 16,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const Text(
                'Vul je code in',
                style: AppTextStyles.headingLg
              ),
              const Text(
                'Je code staat in de uitnodiging die je van je organisatie kreeg.',
                style: AppTextStyles.bodySm,
              ),
              LabeledDivider(label: 'of typ de code'),
              Stack(
                children: [
                  CodeBoxes(code: _code),
                  Positioned.fill(
                    child: Opacity(
                      opacity: 0,
                      alwaysIncludeSemantics: true,
                      child: TextField(
                        onChanged: (value) => setState(() =>  _code = value.toUpperCase()),
                        textCapitalization: TextCapitalization.characters,
                        inputFormatters: [
                          FilteringTextInputFormatter.allow(RegExp('[A-Za-z0-9]')),
                          LengthLimitingTextInputFormatter(8),
                        ],
                      ),
                    ),
                  )
                ],
              ),
              const Spacer(),
              AppButton(
                label: 'Doorgaan', 
                primary: true,
                onPressed: _code.length != 8 ? null : () {})
            ],
          )
        ),
      )
    );
  }
}