import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';

class CodeBoxes extends StatelessWidget {
  const CodeBoxes({
    super.key,
    required this.code,
    required this.activeIndex,
    required this.onBoxTap,
  });

  final String code;
  final int activeIndex;
  final ValueChanged<int> onBoxTap;

  @override
  Widget build(BuildContext context) {
    return Row(
      spacing: 8,
      children: [
        for (var i = 0; i < 8; i++) ...[
          if (i == 4) const Text('-', style: AppTextStyles.bodyLg),
          Expanded(
            child: GestureDetector(
              onTap: () => onBoxTap(i),
              child: Container(
                height: 52,
                alignment: Alignment.center,
                decoration: BoxDecoration(
                  color: Colors.white,
                  borderRadius: BorderRadius.circular(12),
                  border: Border.all(
                    color: i == activeIndex
                        ? AppColors.brand600
                        : AppColors.line2,
                  ),
                ),
                child: Text(
                  i < code.length ? code[i] : '',
                  style: AppTextStyles.bodyLg,
                ),
              ),
            ),
          ),
        ],
      ],
    );
  }
}
