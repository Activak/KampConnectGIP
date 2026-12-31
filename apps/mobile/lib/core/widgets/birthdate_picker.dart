import 'package:cupertino_ui/cupertino_ui.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/theme/app_textfield_decoration.dart';

/// Veld met label dat bij een tik een popup met het iOS-datumwiel opent.
///
/// Het scherm bewaart de gekozen datum zelf: geef ze mee via [value] en
/// werk ze bij in [onChanged].
class BirthdatePicker extends StatefulWidget {
  const BirthdatePicker({
    super.key,
    required this.value,
    required this.onChanged,
    this.label = 'Geboortedatum',
    this.initialDate,
  });

  /// De gekozen datum; null zolang er niets gekozen is.
  final DateTime? value;

  /// Wordt opgeroepen met de nieuwe datum wanneer de gebruiker op "Klaar" tikt.
  final ValueChanged<DateTime> onChanged;

  /// Tekst boven het veld.
  final String label;

  /// Datum waarop het wiel start als er nog niets gekozen is.
  /// Standaard 30 jaar geleden.
  final DateTime? initialDate;

  @override
  State<BirthdatePicker> createState() => _BirthdatePickerState();
}

class _BirthdatePickerState extends State<BirthdatePicker> {
  final TextEditingController _controller = TextEditingController();

  @override
  void initState() {
    super.initState();
    _controller.text = _format(widget.value);
  }

  @override
  void didUpdateWidget(BirthdatePicker oldWidget) {
    super.didUpdateWidget(oldWidget);
    // Het scherm kan de waarde ook van buitenaf wijzigen of leegmaken.
    if (oldWidget.value != widget.value) {
      _controller.text = _format(widget.value);
    }
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  /// Zet een datum om naar dd/mm/jjjj voor weergave.
  String _format(DateTime? date) {
    if (date == null) return '';
    final day = date.day.toString().padLeft(2, '0');
    final month = date.month.toString().padLeft(2, '0');
    return '$day/$month/${date.year}';
  }

  /// Opent de popup met het datumwiel.
  Future<void> _pick() async {
    // Toetsenbord van andere velden sluiten voor de popup opent.
    FocusScope.of(context).unfocus();

    final now = DateTime.now();
    final today = DateTime(now.year, now.month, now.day);

    // Tijdelijke waarde: pas overnemen bij "Klaar", zodat "Annuleer" niets wijzigt.
    var tempDate = widget.value ??
        widget.initialDate ??
        DateTime(now.year - 30, now.month, now.day);
    if (tempDate.isAfter(today)) tempDate = today;

    final picked = await showCupertinoModalPopup<DateTime>(
      context: context,
      builder: (popupContext) => Container(
        height: 300,
        decoration: const BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.vertical(top: Radius.circular(22)),
        ),
        child: SafeArea(
          top: false,
          child: Column(
            children: [
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  CupertinoButton(
                    onPressed: () => Navigator.pop(popupContext),
                    child: const Text(
                      'Annuleer',
                      style: TextStyle(color: AppColors.ink2),
                    ),
                  ),
                  CupertinoButton(
                    onPressed: () => Navigator.pop(popupContext, tempDate),
                    child: const Text(
                      'Klaar',
                      style: TextStyle(
                        color: AppColors.brand600,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                  ),
                ],
              ),
              Expanded(
                child: CupertinoDatePicker(
                  mode: CupertinoDatePickerMode.date,
                  dateOrder: DatePickerDateOrder.dmy,
                  initialDateTime: tempDate,
                  minimumYear: 1900,
                  maximumDate: today,
                  onDateTimeChanged: (date) => tempDate = date,
                ),
              ),
            ],
          ),
        ),
      ),
    );

    // Geannuleerd (of buiten de popup getikt) of widget intussen weg.
    if (picked == null || !mounted) return;

    _controller.text = _format(picked);
    widget.onChanged(picked);
  }

  @override
  Widget build(BuildContext context) {
    return Column(
      mainAxisSize: MainAxisSize.min,
      crossAxisAlignment: CrossAxisAlignment.start,
      spacing: 6,
      children: [
        Text(widget.label, style: AppTextStyles.ink),
        TextField(
          controller: _controller,
          readOnly: true,
          onTap: _pick,
          decoration: AppTextFieldDecoration.defaultDecoration.copyWith(
            hintText: 'dd/mm/jjjj',
            suffixIcon: const Icon(Icons.calendar_today_outlined, size: 20),
          ),
        ),
      ],
    );
  }
}
