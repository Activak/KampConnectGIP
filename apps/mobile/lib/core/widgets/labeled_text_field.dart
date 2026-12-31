import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/theme/app_textfield_decoration.dart';

Widget buildTextField({
  required String label,
  required TextEditingController controller,
  bool automaticCapitalization = false,
}) {
  return Container(
    clipBehavior: Clip.antiAlias,
    decoration: BoxDecoration(),
    child: Column(
      mainAxisSize: MainAxisSize.min,
      mainAxisAlignment: MainAxisAlignment.start,
      crossAxisAlignment: CrossAxisAlignment.start,
      spacing: 6,
      children: [
        Text(label, style: AppTextStyles.ink),
        TextField(
          controller: controller,
          decoration: AppTextFieldDecoration.defaultDecoration,
          textCapitalization: automaticCapitalization
              ? TextCapitalization.words
              : TextCapitalization.none,
        ),
      ],
    ),
  );
}
