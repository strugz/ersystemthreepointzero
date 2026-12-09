<script setup lang="ts">
import { computed, reactive, watch } from 'vue';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import { addDaysIso, todayIso } from '@/shared/format';
import { jobGradeItems } from '@/shared/jobGrades';
import type { JobGradeOption } from '@/shared/jobGrades';
import { fieldErrors, personItems, textOrNull } from '../forms';
import type { FieldErrors } from '../forms';
import { targetTypeOptions } from '../labels';
import type { CreateRateAssignmentInput, DepartmentOption, PersonOption, RateAssignment, RateTargetType, UpdateRateAssignmentInput } from '../types';

/**
 * Assigns a profile to one target. The target type decides the single field sent (person, job
 * grade, department, or nothing for company-wide). An open assignment of this profile for the same
 * target is closed by the server; other profiles on the target stay, since rates resolve per
 * category. Starting before today while ending one needs the backdate override and a reason; a
 * first assignment of the profile for a target only fills a gap.
 *
 * With `editing`, it corrects that assignment in place instead: the profile stays, a reason is
 * required, the period may not overlap another assignment of the profile for the target, and the override is
 * needed only when the correction changes a day before today.
 */
const props = withDefaults(
  defineProps<{
    modelValue: boolean;
    profileId: number;
    profileName: string;
    people: PersonOption[];
    departments: DepartmentOption[];
    jobGrades: JobGradeOption[];
    /** Every assignment, ended ones included; null while unknown (then any backdate asks for the override). */
    existing?: RateAssignment[] | null;
    /** The assignment being corrected; null to create a new one. */
    editing?: RateAssignment | null;
    saving?: boolean;
    errors?: FieldErrors;
  }>(),
  { existing: null, editing: null, saving: false, errors: null },
);

const { compact } = useLayoutMode();

const emit = defineEmits<{
  'update:modelValue': [value: boolean];
  save: [input: CreateRateAssignmentInput];
  update: [input: UpdateRateAssignmentInput];
}>();

interface Form {
  targetType: RateTargetType;
  userId: number | null;
  jobGrade: string;
  departmentId: number | null;
  effectiveFrom: string;
  effectiveTo: string | null;
  changeReason: string;
  backdateOverride: boolean;
}

const today = todayIso();
const blank = (): Form => ({
  targetType: 'Individual',
  userId: null,
  jobGrade: '',
  departmentId: null,
  effectiveFrom: today,
  effectiveTo: null,
  changeReason: '',
  backdateOverride: false,
});

const fromAssignment = (a: RateAssignment): Form => ({
  targetType: a.targetType,
  userId: a.userId,
  jobGrade: a.jobGrade ?? '',
  departmentId: a.departmentId,
  effectiveFrom: a.effectiveFrom,
  effectiveTo: a.effectiveTo,
  changeReason: '',
  backdateOverride: false,
});

const form = reactive<Form>(blank());
const isEdit = computed(() => !!props.editing);

watch(
  () => props.modelValue,
  (open) => {
    if (open) Object.assign(form, props.editing ? fromAssignment(props.editing) : blank());
  },
);

const personOptions = computed(() => personItems(props.people));
const departmentItems = computed(() => props.departments.map((d) => ({ value: d.id, title: d.name })));
const gradeItems = computed(() => jobGradeItems(props.jobGrades, props.editing?.jobGrade));

const sameTarget = (a: RateAssignment) => {
  if (a.profileId !== props.profileId || a.targetType !== form.targetType) return false;
  switch (form.targetType) {
    case 'Individual':
      return a.userId === form.userId;
    case 'Grade':
      return a.jobGrade === form.jobGrade.trim();
    case 'Department':
      return a.departmentId === form.departmentId;
    default:
      return true;
  }
};

// Mirrors the server: the new assignment ends any of this profile for the same target that overlaps its period.
// With none, a past start only fills a gap (e.g. claims from before go-live).
const replacesEarlierAssignment = computed(() => {
  if (!props.existing) return true;
  const from = form.effectiveFrom;
  const to = form.effectiveTo || null;
  return props.existing.some((a) => sameTarget(a) && (!to || a.effectiveFrom <= to) && (!a.effectiveTo || a.effectiveTo >= from));
});
const targetChanged = computed(() => {
  const a = props.editing;
  if (!a) return false;
  return (
    a.targetType !== form.targetType ||
    (form.targetType === 'Individual' && a.userId !== form.userId) ||
    (form.targetType === 'Grade' && (a.jobGrade ?? '') !== form.jobGrade.trim()) ||
    (form.targetType === 'Department' && a.departmentId !== form.departmentId)
  );
});

// Mirrors RateRules.AssignmentCorrectionStart: the first day the correction changes who gets the
// profile. A new target changes the whole period; moved dates only the days between old and new.
const correctionStart = computed<string | null>(() => {
  const a = props.editing;
  if (!a || !form.effectiveFrom) return null;
  const min = (x: string, y: string) => (x < y ? x : y);
  if (targetChanged.value) return min(a.effectiveFrom, form.effectiveFrom);
  let first = a.effectiveFrom !== form.effectiveFrom ? min(a.effectiveFrom, form.effectiveFrom) : null;
  const oldTo = a.effectiveTo;
  const newTo = form.effectiveTo || null;
  if (oldTo !== newTo) {
    // The first day covered by one end and not the other.
    const end = oldTo && newTo ? min(oldTo, newTo) : (oldTo ?? newTo)!;
    const changed = addDaysIso(end, 1);
    first = first && first < changed ? first : changed;
  }
  return first;
});

const isBackdated = computed(() =>
  isEdit.value
    ? !!correctionStart.value && correctionStart.value < today
    : !!form.effectiveFrom && form.effectiveFrom < today && replacesEarlierAssignment.value,
);
watch(isBackdated, (b) => {
  if (!b) form.backdateOverride = false;
});
const reasonRequired = computed(() => isBackdated.value || isEdit.value);
const reasonMissing = computed(() => reasonRequired.value && !form.changeReason.trim());
const toBeforeFrom = computed(() => !!form.effectiveTo && !!form.effectiveFrom && form.effectiveTo < form.effectiveFrom);

const targetChosen = computed(() => {
  switch (form.targetType) {
    case 'Individual':
      return form.userId !== null;
    case 'Grade':
      return gradeItems.value.some((g) => g.value === form.jobGrade);
    case 'Department':
      return form.departmentId !== null;
    default:
      return true;
  }
});

const canSave = computed(
  () =>
    !props.saving &&
    targetChosen.value &&
    !toBeforeFrom.value &&
    !(isEdit.value && (!form.effectiveFrom || reasonMissing.value)) &&
    (!isBackdated.value || (form.backdateOverride && !reasonMissing.value)),
);

const err = (field: string) => fieldErrors(props.errors, field);

function save() {
  if (!canSave.value) return;
  const t = form.targetType;
  if (props.editing) {
    emit('update', {
      targetType: t,
      userId: t === 'Individual' ? form.userId : null,
      jobGrade: t === 'Grade' ? form.jobGrade.trim() : null,
      departmentId: t === 'Department' ? form.departmentId : null,
      effectiveFrom: form.effectiveFrom,
      effectiveTo: form.effectiveTo || null,
      changeReason: form.changeReason.trim(),
      backdateOverride: isBackdated.value && form.backdateOverride,
      rowVersion: props.editing.rowVersion,
    });
    return;
  }
  emit('save', {
    profileId: props.profileId,
    targetType: t,
    userId: t === 'Individual' ? form.userId : null,
    jobGrade: t === 'Grade' ? form.jobGrade.trim() : null,
    departmentId: t === 'Department' ? form.departmentId : null,
    effectiveFrom: form.effectiveFrom || null,
    effectiveTo: form.effectiveTo || null,
    changeReason: textOrNull(form.changeReason),
    backdateOverride: isBackdated.value && form.backdateOverride,
  });
}

function close() {
  emit('update:modelValue', false);
}
</script>

<template>
  <v-dialog :model-value="modelValue" max-width="560" :fullscreen="compact" scrollable :persistent="saving" @update:model-value="close">
    <v-card>
      <v-card-title class="text-subtitle-1 font-weight-bold">{{ isEdit ? `Edit assignment · ${profileName}` : `Assign ${profileName}` }}</v-card-title>
      <v-card-text>
        <v-form :disabled="saving" @submit.prevent="save">
          <fieldset class="group">
            <legend class="lbl">Applies to</legend>
            <v-radio-group v-model="form.targetType" inline hide-details="auto" :error-messages="err('targetType')">
              <v-radio v-for="o in targetTypeOptions" :key="o.value" :value="o.value" :label="o.title" />
            </v-radio-group>
          </fieldset>

          <div class="mt-3">
            <v-autocomplete
              v-if="form.targetType === 'Individual'"
              v-model="form.userId"
              :items="personOptions"
              item-props
              label="Person *"
              :error-messages="err('userId')"
            />
            <v-select
              v-else-if="form.targetType === 'Grade'"
              v-model="form.jobGrade"
              :items="gradeItems"
              label="Job grade *"
              :error-messages="err('jobGrade')"
            />
            <v-autocomplete
              v-else-if="form.targetType === 'Department'"
              v-model="form.departmentId"
              :items="departmentItems"
              label="Department *"
              :error-messages="err('departmentId')"
              :no-data-text="departments.length ? 'No match' : 'No departments available'"
            />
            <v-alert v-else type="info" variant="tonal" density="compact">
              Company-wide applies to everyone without a more specific assignment.
            </v-alert>
          </div>

          <v-row dense class="mt-1">
            <v-col cols="6">
              <v-text-field v-model="form.effectiveFrom" type="date" label="Effective from" :error-messages="err('effectiveFrom')" />
            </v-col>
            <v-col cols="6">
              <v-text-field
                v-model="form.effectiveTo"
                type="date"
                :min="form.effectiveFrom || undefined"
                label="Effective to"
                clearable
                :error-messages="toBeforeFrom ? ['Ends before it starts.'] : err('effectiveTo')"
              />
            </v-col>
          </v-row>

          <p v-if="isEdit" class="text-caption text-medium-emphasis mb-2">
            Corrects this assignment in place; filed reports keep their amounts. The period cannot overlap another assignment of this profile for the same target.
          </p>
          <p v-else class="text-caption text-medium-emphasis mb-2">
            An open assignment of this profile for the same target is ended automatically. Other profiles on the target stay.
          </p>

          <v-expand-transition>
            <div v-if="isBackdated">
              <v-alert type="warning" variant="tonal" density="compact" class="mb-2">
                {{ isEdit ? 'This correction changes days before today.' : 'This assignment starts before today.' }} Confirm the backdate and give a reason.
              </v-alert>
              <v-checkbox v-model="form.backdateOverride" color="warning" label="Backdate override" hide-details="auto" :error-messages="err('backdateOverride')" />
            </div>
          </v-expand-transition>

          <v-textarea
            v-model="form.changeReason"
            :label="reasonRequired ? 'Reason for change *' : 'Reason for change (optional)'"
            rows="2"
            auto-grow
            maxlength="500"
            counter
            class="mt-2"
            :error-messages="err('changeReason') ?? (reasonMissing && form.backdateOverride && !isEdit ? ['A reason is required to backdate.'] : undefined)"
          />
        </v-form>
      </v-card-text>
      <v-divider />
      <v-card-actions class="px-4 py-3">
        <v-spacer />
        <v-btn class="press" variant="text" :disabled="saving" @click="close">Cancel</v-btn>
        <v-btn class="press" color="primary" variant="flat" :loading="saving" :disabled="!canSave" @click="save">{{ isEdit ? 'Save changes' : 'Assign' }}</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<style scoped>
.group {
  border: 0;
  margin: 0;
  padding: 0;
  min-width: 0;
}
</style>
