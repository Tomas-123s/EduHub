const labels: Record<string, { name: string; description: string }> = {
  'courses.manage': {
    name: 'إدارة الكورسات',
    description: 'إنشاء الكورسات وتعديلها ونشرها وإدارة الصفوف المستهدفة.',
  },
  'content.manage': {
    name: 'إدارة المحتوى والدروس',
    description: 'إنشاء أقسام الكورس والدروس وتعديلها ونشرها.',
  },
  'videos.manage': {
    name: 'إدارة الفيديوهات',
    description: 'إضافة بيانات الفيديوهات وتحديث حالتها وإدارة حذفها.',
  },
  'enrollments.manage': {
    name: 'إدارة تسجيل الطلاب',
    description: 'إدارة تسجيل الطلاب في الكورسات.',
  },
  'payments.review': {
    name: 'مراجعة المدفوعات',
    description: 'مراجعة إيصالات الدفع وتأكيد المدفوعات النقدية.',
  },
  'discounts.manage': {
    name: 'إدارة الخصومات',
    description: 'إنشاء الخصومات وربطها بالكورسات وتحديثها.',
  },
  'assessments.manage': {
    name: 'إدارة الامتحانات والواجبات',
    description: 'إنشاء الامتحانات والواجبات وأسئلتها ونشرها.',
  },
  'assessments.grade': {
    name: 'تصحيح الامتحانات والواجبات',
    description: 'مراجعة إجابات الطلاب وتسجيل الدرجات.',
  },
  'posts.manage': {
    name: 'إدارة المنشورات',
    description: 'كتابة المنشورات وتحديد جمهورها وإدارتها.',
  },
  'members.manage': {
    name: 'إدارة الأعضاء والصلاحيات',
    description: 'إضافة أعضاء المساحة وإدارة عضوياتهم وصلاحياتهم.',
  },
};

export function getPermissionName(permissionKey: string): string {
  return labels[permissionKey]?.name ?? permissionKey;
}

export function getPermissionDescription(permissionKey: string, fallback?: string | null): string {
  return labels[permissionKey]?.description ?? fallback ?? '';
}

export function getRoleName(roleName: string): string {
  const roleNames: Record<string, string> = {
    PlatformAdmin: 'مدير المنصة',
    Student: 'طالب',
    Assistant: 'مساعد',
  };
  return roleNames[roleName] ?? roleName;
}

export function getRoleScopeName(scope: string): string {
  return scope === 'Global' ? 'عام' : scope === 'TeacherSpace' ? 'مساحة مدرس' : scope;
}
