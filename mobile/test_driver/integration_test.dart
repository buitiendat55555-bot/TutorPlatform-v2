// Driver cho `flutter drive --profile` (scripts/demo-e2e.sh --profile): ghi
// reportData của integration_test (số đo khung hình) vào
// build/integration_response_data.json.
import 'package:integration_test/integration_test_driver.dart';

Future<void> main() => integrationDriver();
