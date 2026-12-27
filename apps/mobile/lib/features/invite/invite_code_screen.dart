import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/widgets/app_button.dart';
import 'package:mobile/core/widgets/code_boxes.dart';
import 'package:mobile/core/widgets/labeled_divider.dart';
import 'package:mobile/features/invite/invite_api.dart';
import 'package:mobile/features/invite/invite_confirm_screen.dart';
import 'package:mobile/features/invite/invite_preview.dart';

class InviteCodeScreen extends StatefulWidget {
  const InviteCodeScreen({super.key});

  @override
  State<InviteCodeScreen> createState() => _InviteCodeScreenState();
}

class _InviteCodeScreenState extends State<InviteCodeScreen> {
  final _controller = TextEditingController();
  String get _code => _controller.text.toUpperCase();
  final _focusNode = FocusNode();
  int _activeIndex = 0;
  bool _isLoading = false;

  @override
  void dispose() {
    _controller.dispose();
    _focusNode.dispose();
    super.dispose();
  }

  void _selectBox(int index) {
    final target = index < _code.length ? index : _code.length;

    _focusNode.requestFocus();
    SystemChannels.textInput.invokeMethod('TextInput.show');
    _controller.selection = TextSelection(
      baseOffset: target, 
      extentOffset: target < _code.length ? target + 1 : target, 
    );

    setState(() => _activeIndex = target);
  }


  Future<void> _showInvite(InvitePreview preview, String inviteCode) {
    return Navigator.of(context).push(MaterialPageRoute(builder: (context) => InviteConfirmScreen(preview: preview, code: inviteCode)));
  }

  Future<void> _openInvite() async {
    setState(() => _isLoading = true);

    InvitePreview? preview;

    var message = 'Deze code werkt niet.';

    try{
      preview = await fetchInvitePreview(_code);
    } catch (_) {
      message = 'Er ging iets mis. Probeer het opnieuw.';
    }

    if (!mounted) return;
    setState(() => _isLoading = false);

    if (preview == null) {
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(message)));
      return;
    }

    _showInvite(preview, _code);
  }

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
                  CodeBoxes(code: _code, activeIndex: _activeIndex, onBoxTap: _selectBox,),
                  Positioned.fill(
                    child: IgnorePointer(
                      child: Opacity(
                        opacity: 0,
                        alwaysIncludeSemantics: true,
                        child: TextField(
                          onChanged: (value) => setState(() =>  _activeIndex = _controller.selection.baseOffset),
                          textCapitalization: TextCapitalization.characters,
                          inputFormatters: [
                            FilteringTextInputFormatter.allow(RegExp('[A-Za-z0-9]')),
                            LengthLimitingTextInputFormatter(8),
                          ],
                          controller: _controller,
                          focusNode: _focusNode,
                          autocorrect: false,
                        ),
                      ),
                    ),
                  )
                ],
              ),
              const Spacer(),
              AppButton(
                label: 'Doorgaan', 
                primary: true,
                onPressed: _code.length != 8 || _isLoading ? null : _openInvite)
            ],
          )
        ),
      )
    );
  }
}