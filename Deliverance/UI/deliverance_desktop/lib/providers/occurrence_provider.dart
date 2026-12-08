import 'package:deliverance_desktop/models/occurrence.dart';
import 'package:deliverance_desktop/providers/base_provider.dart';

class OccurrenceProvider extends BaseProvider<Occurrence> {
  OccurrenceProvider() : super("Occurrence");
  @override
  Occurrence fromJson(data) {
    return Occurrence.fromJson(data);
  }

  Future<List<Occurrence>> getAllIncludingRetired() async {
    const pageSize = 100;
    final occurrences = <Occurrence>[];
    var page = 1;
    while (true) {
      final result = await get(
        filter: {
          'Page': page,
          'PageSize': pageSize,
          'IncludeTotalCount': true,
          'SortBy': 'Id',
          'IncludeRetired': true,
        },
      );
      final items = result.items ?? [];
      occurrences.addAll(items);
      final total = result.totalCount ?? occurrences.length;
      if (items.length < pageSize || occurrences.length >= total) break;
      page++;
    }
    return occurrences;
  }
}
