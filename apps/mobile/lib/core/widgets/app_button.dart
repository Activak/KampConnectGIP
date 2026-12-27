import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';

class AppButton extends StatelessWidget {
  const AppButton({
    super.key,
    required this.label,
    required this.onPressed,
    this.primary = false,
  });

  final String label;
  final VoidCallback? onPressed;
  final bool primary;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: double.infinity,
      
      child: DecoratedBox(
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(999),
          boxShadow: primary && onPressed != null 
              ? const [
                BoxShadow(color: Color(0x2E2F7A5C), offset: Offset(0, 2), blurRadius: 6),
                BoxShadow(color: Color(0x3827634B), offset: Offset(0, 6), blurRadius: 18)
              ]
              : const [
              ] 
        ),
        child: FilledButton(
          onPressed: onPressed,
          style: FilledButton.styleFrom(
            backgroundColor: primary ? AppColors.brand600 : AppColors.brand50,
            foregroundColor: primary ? Colors.white : AppColors.brand700,
            padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 11),
            textStyle: AppTextStyles.button,
            minimumSize: const Size.fromHeight(48)
          ),
          child: Text(label),
        ),
      ),
    );
  }
}