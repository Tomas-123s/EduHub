import type { StudyYear } from '../types/api';

const STUDY_YEAR_ARABIC_BY_ID: Record<number, string> = {
  1: 'الصف الأول الابتدائي',
  2: 'الصف الثاني الابتدائي',
  3: 'الصف الثالث الابتدائي',
  4: 'الصف الرابع الابتدائي',
  5: 'الصف الخامس الابتدائي',
  6: 'الصف السادس الابتدائي',
  7: 'الصف الأول الإعدادي',
  8: 'الصف الثاني الإعدادي',
  9: 'الصف الثالث الإعدادي',
  10: 'الصف الأول الثانوي',
  11: 'الصف الثاني الثانوي',
  12: 'الصف الثالث الثانوي',
};

const STAGE_ARABIC: Record<string, string> = {
  Primary: 'المرحلة الابتدائية',
  Preparatory: 'المرحلة الإعدادية',
  Secondary: 'المرحلة الثانوية',
};

export function getStudyYearArabicName(year: Pick<StudyYear, 'studyYearId' | 'name'>): string {
  return STUDY_YEAR_ARABIC_BY_ID[year.studyYearId] ?? year.name;
}

export function getStageArabicName(stage: string): string {
  return STAGE_ARABIC[stage] ?? stage;
}
