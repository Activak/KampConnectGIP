import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';

class LabeledDivider extends StatelessWidget {
  const LabeledDivider({
    super.key,
    required this.label,
    });

  final String label;

  @override
  Widget build(BuildContext context) {
    return Row(
      spacing: 12,
      children: [
        Expanded(child: Divider(color: AppColors.line2, height: 1),),
        Text(
          label,
          style: AppTextStyles.caption
        ),
        Expanded(child: Divider(color: AppColors.line2, height: 1),)
      ]
    );
  }
}