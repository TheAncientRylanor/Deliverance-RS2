import 'package:json_annotation/json_annotation.dart';

part 'occurrence.g.dart';

@JsonSerializable()
class Occurrence {
  final int? id;
  final String? question;
  final bool isActive;

  Occurrence({this.id, this.question, this.isActive = true});

  factory Occurrence.fromJson(Map<String, dynamic> json) =>
      _$OccurrenceFromJson(json);

  Map<String, dynamic> toJson() => _$OccurrenceToJson(this);
}
