<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useDisplay } from 'vuetify';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import { useSessionStore } from '@/app/stores/session';
import AppTestDeleteButton from '@/shared/ui/AppTestDeleteButton.vue';
import AuthenticatedLayout from '@/layouts/AuthenticatedLayout.vue';
import type { Crumb } from '@/layouts/AuthenticatedLayout.vue';
import AppConfirmDialog from '@/shared/ui/AppConfirmDialog.vue';
import { formatDateTime } from '@/shared/format';
import { jobGradeName } from '@/shared/jobGrades';
import { useSnackbar } from '@/shared/composables/useSnackbar';
import { ApiError } from '@/shared/api/client';
import { adminApi } from '@/features/admin/api';
import UserForm from '@/features/admin/components/UserForm.vue';
import RoleGrantsCard from '@/features/admin/components/RoleGrantsCard.vue';
import SignatureUpload from '@/features/admin/components/SignatureUpload.vue';
import ResetPasswordDialog from '@/features/admin/components/ResetPasswordDialog.vue';
import { roleLabel } from '@/features/auth/labels';
import type { UserRole } from '@/features/auth/types';
import type { CreateUserInput, Department, JobGrade, RoleGrant, UserDetail } from '@/features/admin/types';

const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const snack = useSnackbar();
const { lgAndUp } = useDisplay();
const { compact } = useLayoutMode();
const userId = Number(route.params.id);

const user = ref<UserDetail | null>(null);
const otherDepartmentsText = computed(() => {
  const u = user.value;
  const names = (u?.otherDepartments ?? []).map((d) => d.name).join(', ');
  if (!u?.multiDepartmentEnabled) return names ? `Off (kept: ${names})` : 'Off: main department only';
  return names || 'On, but none listed yet';
});
const loading = ref(true);
const loadError = ref<string | null>(null);
const departments = ref<Department[]>([]);
const jobGrades = ref<JobGrade[]>([]);
/** Undefined until the settings load; the form then falls back to its default domain. */
const emailDomains = ref<string[] | undefined>(undefined);

async function load() {
  loading.value = true;
  loadError.value = null;
  try {
    user.value = await adminApi.getUser(userId);
  } catch (err) {
    loadError.value =
      err instanceof ApiError && err.status === 404
        ? 'User not found.'
        : err instanceof ApiError && err.status === 403
          ? 'You are not allowed to view this account.'
          : 'Unable to load the account.';
  } finally {
    loading.value = false;
  }
}

async function loadLookups() {
  const [d, s, g] = await Promise.allSettled([adminApi.departments(), adminApi.settings(), adminApi.jobGrades()]);
  if (d.status === 'fulfilled') departments.value = d.value;
  if (g.status === 'fulfilled') jobGrades.value = g.value;
  // An API older than the domain list sends none; keep the form's default.
  if (s.status === 'fulfilled' && s.value.emailDomains?.length) emailDomains.value = s.value.emailDomains;
}

onMounted(async () => {
  if (!Number.isInteger(userId) || userId <= 0) {
    loading.value = false;
    loadError.value = 'User not found.';
    return;
  }
  await Promise.all([load(), loadLookups()]);
});

// A 409 means another administrator changed the account; reload so the user sees the current state.
async function handleMutationError(err: unknown, fallback: string): Promise<Record<string, string[]> | null> {
  snack.fromError(err, fallback);
  if (err instanceof ApiError && err.status === 409) {
    await load();
  }
  return err instanceof ApiError && err.problem?.errors ? err.problem.errors : null;
}

const isSelf = computed(() => user.value?.id === session.user?.userId);
const crumbs = computed<Crumb[]>(() => [{ title: 'Users', to: { name: 'admin-users' } }, { title: user.value?.fullName ?? 'User' }]);

const activeRoles = computed(() => user.value?.roleGrants.filter((g) => g.status === 'Active').map((g) => roleLabel(g.role)) ?? []);

// ---- profile ----------------------------------------------------------------
const editOpen = ref(false);
const savingProfile = ref(false);
const profileErrors = ref<Record<string, string[]> | null>(null);

async function saveProfile(input: CreateUserInput) {
  if (!user.value) return;
  savingProfile.value = true;
  profileErrors.value = null;
  try {
    user.value = await adminApi.updateUser(userId, {
      fullName: input.fullName,
      position: input.position,
      jobGrade: input.jobGrade,
      email: input.email,
      mobileNo: input.mobileNo,
      departmentId: input.departmentId,
      costCenterId: input.costCenterId,
      workWithEnabled: input.workWithEnabled,
      crmEmployeeId: input.crmEmployeeId,
      r47ReviewedBy: input.r47ReviewedBy,
      hasFleetCard: input.hasFleetCard,
      multiDepartmentEnabled: input.multiDepartmentEnabled,
      otherDepartmentIds: input.otherDepartmentIds,
      mdmpiAppUsername: input.mdmpiAppUsername,
      rowVersion: user.value.rowVersion,
    });
    editOpen.value = false;
    snack.success('Profile saved.');
  } catch (err) {
    profileErrors.value = await handleMutationError(err, 'Unable to save the profile.');
  } finally {
    savingProfile.value = false;
  }
}

// ---- active / inactive ---------------------------------------------------------
const activeDialog = ref(false);
const togglingActive = ref(false);

async function toggleActive() {
  if (!user.value) return;
  togglingActive.value = true;
  try {
    const next = !user.value.isActive;
    user.value = await adminApi.setActive(userId, { isActive: next, rowVersion: user.value.rowVersion });
    activeDialog.value = false;
    snack.success(next ? 'Account activated.' : 'Account deactivated.');
  } catch (err) {
    await handleMutationError(err, 'Unable to change the account status.');
  } finally {
    togglingActive.value = false;
  }
}

// ---- password ---------------------------------------------------------------
const passwordOpen = ref(false);
const savingPassword = ref(false);
const passwordErrors = ref<Record<string, string[]> | null>(null);

async function resetPassword(newPassword: string) {
  savingPassword.value = true;
  passwordErrors.value = null;
  try {
    await adminApi.resetPassword(userId, newPassword);
    passwordOpen.value = false;
    snack.success('Password reset.');
  } catch (err) {
    passwordErrors.value = await handleMutationError(err, 'Unable to reset the password.');
  } finally {
    savingPassword.value = false;
  }
}

// ---- signature --------------------------------------------------------------
const uploadingSignature = ref(false);
// Bumped after each upload so the preview <img> fetches the new image instead of a cached one.
const signatureVersion = ref(0);
const signatureSummary = computed(() => {
  if (!user.value?.hasSignature) return 'Not on file';
  return user.value.signatureStatus === 'Pending' ? 'Waiting for Finance' : 'Approved';
});
const signatureUrl = computed(() => (user.value?.hasSignature ? adminApi.signatureUrl(userId, signatureVersion.value) : null));

async function uploadSignature(file: File) {
  uploadingSignature.value = true;
  try {
    user.value = await adminApi.uploadSignature(userId, file);
    signatureVersion.value += 1;
    snack.success('Signature saved.');
  } catch (err) {
    await handleMutationError(err, 'Unable to upload the signature.');
  } finally {
    uploadingSignature.value = false;
  }
}

const removeSignatureDialog = ref(false);
const removingSignature = ref(false);

async function removeSignature() {
  removingSignature.value = true;
  try {
    user.value = await adminApi.deleteSignature(userId);
    removeSignatureDialog.value = false;
    snack.success('Signature removed.');
  } catch (err) {
    await handleMutationError(err, 'Unable to remove the signature.');
    removeSignatureDialog.value = false;
  } finally {
    removingSignature.value = false;
  }
}

// ---- roles ------------------------------------------------------------------
const rolesCard = ref<InstanceType<typeof RoleGrantsCard> | null>(null);
const actingRole = ref(false);
const grantErrors = ref<Record<string, string[]> | null>(null);

async function grantRole(role: UserRole, note: string | null) {
  actingRole.value = true;
  grantErrors.value = null;
  try {
    user.value = await adminApi.grantRole(userId, { role, note });
    rolesCard.value?.closeGrant();
    snack.success(`${roleLabel(role)} granted.`);
  } catch (err) {
    grantErrors.value = await handleMutationError(err, 'Unable to grant the role.');
  } finally {
    actingRole.value = false;
  }
}

async function revoke(grant: RoleGrant, note: string | null) {
  actingRole.value = true;
  try {
    user.value = await adminApi.revokeRole(userId, grant.role, { note, rowVersion: grant.rowVersion });
    rolesCard.value?.closeAction();
    snack.success(`${roleLabel(grant.role)} revoked.`);
  } catch (err) {
    await handleMutationError(err, 'Unable to revoke the role.');
  } finally {
    actingRole.value = false;
  }
}
</script>

<template>
  <AuthenticatedLayout :crumbs="crumbs" :back="{ name: 'admin-users' }">
    <template v-if="user && !isSelf" #actions>
      <v-btn class="press" variant="outlined" prepend-icon="mdi-lock-reset" @click="passwordOpen = true">Reset password</v-btn>
      <v-btn class="press" :color="user.isActive ? 'error' : 'success'" variant="tonal" :prepend-icon="user.isActive ? 'mdi-account-off-outline' : 'mdi-account-check-outline'" @click="activeDialog = true">
        {{ user.isActive ? 'Deactivate' : 'Activate' }}
      </v-btn>
      <AppTestDeleteButton text kind="users" :id="user.id" :label="`the account ${user.username}`" @deleted="router.push({ name: 'admin-users' })" />
    </template>
    <v-progress-linear v-if="loading" indeterminate color="primary" height="2" />

    <v-alert v-else-if="loadError" type="error" class="mt-2">
      {{ loadError }}
      <template #append>
        <v-btn class="press" size="small" variant="text" @click="load">Retry</v-btn>
        <v-btn class="press" size="small" variant="text" @click="router.push({ name: 'admin-users' })">Back to users</v-btn>
      </template>
    </v-alert>

    <template v-else-if="user">
      <div class="d-flex align-start ga-3 flex-wrap mb-5">
        <div class="flex-grow-1" style="min-width: 0">
          <div class="d-flex align-center ga-2 flex-wrap">
            <h1 class="page-title mb-0">{{ user.fullName }}</h1>
            <span class="pill" :class="user.isActive ? 'pill--success' : 'pill--neutral'">{{ user.isActive ? 'Active' : 'Inactive' }}</span>
            <span v-if="isSelf" class="pill pill--neutral">This is you</span>
          </div>
          <div class="text-body-2 text-medium-emphasis mt-1">
            <span class="mono">{{ user.username }}</span>
            <template v-if="user.position"> · {{ user.position }}</template>
            <template v-if="user.departmentName"> · {{ user.departmentName }}</template>
          </div>
        </div>
      </div>

      <v-alert v-if="isSelf" type="info" variant="tonal" density="compact" class="mb-4">
        An administrator cannot change their own account. Ask another administrator for profile, role or status changes.
      </v-alert>
      <v-alert v-else-if="!user.coolingPeriodElapsed" type="warning" variant="tonal" density="compact" class="mb-4">
        This account is still inside its cooling period and cannot file expense reports yet.
      </v-alert>

      <div class="detail" :class="{ 'detail--wide': lgAndUp }">
        <div class="detail__main">
          <!-- Profile -->
          <v-card>
            <div class="card-h">
              <span class="card-t">Profile</span>
              <v-btn v-if="!editOpen" class="press" size="small" variant="outlined" prepend-icon="mdi-pencil-outline" :disabled="isSelf" @click="editOpen = true">Edit</v-btn>
            </div>
            <div v-if="editOpen" class="pa-4">
              <UserForm
                mode="edit"
                :initial="user"
                :departments="departments"
                :job-grades="jobGrades"
                :email-domains="emailDomains"
                :saving="savingProfile"
                :errors="profileErrors"
                @submit="saveProfile"
                @cancel="editOpen = false"
              />
            </div>
            <div v-else class="profile">
              <div class="field"><span class="lbl">Full name</span><span class="val">{{ user.fullName }}</span></div>
              <div class="field"><span class="lbl">Username</span><span class="val mono">{{ user.username }}</span></div>
              <div class="field"><span class="lbl">Position</span><span class="val" :class="{ muted: !user.position }">{{ user.position || '—' }}</span></div>
              <div class="field"><span class="lbl">Job grade</span><span class="val" :class="{ muted: !user.jobGrade }">{{ jobGradeName(jobGrades, user.jobGrade) || '—' }}</span></div>
              <div class="field"><span class="lbl">Email</span><span class="val" :class="{ muted: !user.email }">{{ user.email || '—' }}</span></div>
              <div class="field"><span class="lbl">Mobile no.</span><span class="val" :class="{ muted: !user.mobileNo }">{{ user.mobileNo || '—' }}</span></div>
              <div class="field"><span class="lbl">Department</span><span class="val" :class="{ muted: !user.departmentName }">{{ user.departmentName || '—' }}</span></div>
              <div class="field">
                <span class="lbl">CRM employee</span>
                <span class="val mono" :class="{ muted: !user.crmEmployeeId }">{{ user.crmEmployeeId || 'Not linked' }}</span>
              </div>
              <div class="field">
                <span class="lbl">MDMPI.App username</span>
                <span class="val mono" :class="{ muted: !user.mdmpiAppUsername }">{{ user.mdmpiAppUsername || 'Not linked' }}</span>
              </div>
              <div class="field">
                <span class="lbl">Reviewed by (R47)</span>
                <span class="val" :class="{ muted: !user.r47ReviewedBy }">{{ user.r47ReviewedBy || 'Department / Rules default' }}</span>
              </div>
              <div class="field"><span class="lbl">Work With</span><span class="val">{{ user.workWithEnabled ? 'Listed on expense lines' : 'Not listed' }}</span></div>
              <div class="field">
                <span class="lbl">Fleet card</span>
                <span class="val" :class="{ muted: !user.hasFleetCard }">{{ user.hasFleetCard ? 'Yes: Gas only for fleet card reasons' : 'None' }}</span>
              </div>
              <div class="field">
                <span class="lbl">Other departments</span>
                <span class="val" :class="{ muted: !user.multiDepartmentEnabled }">{{ otherDepartmentsText }}</span>
              </div>
              <div class="field"><span class="lbl">Created</span><span class="val">{{ formatDateTime(user.createdAt) }}</span></div>
            </div>
          </v-card>

          <RoleGrantsCard
            ref="rolesCard"
            :grants="user.roleGrants"
            :current-user-id="session.user?.userId ?? 0"
            :user-id="user.id"
            :acting="actingRole"
            :grant-errors="grantErrors"
            @grant="grantRole"
            @revoke="revoke"
            @clear-grant-errors="grantErrors = null"
            @deleted="load"
          />

          <SignatureUpload v-if="!lgAndUp" :has-signature="user.hasSignature" :status="user.signatureStatus" :approved-at="user.signatureApprovedAt" :approved-by-name="user.signatureApprovedByName" :image-url="signatureUrl" :uploading="uploadingSignature" :removing="removingSignature" :disabled="isSelf" @upload="uploadSignature" @remove="removeSignatureDialog = true" />
        </div>

        <aside v-if="lgAndUp" class="detail__side">
          <v-card>
            <div class="card-h"><span class="card-t">Summary</span></div>
            <div class="profile profile--stack">
              <div class="field"><span class="lbl">Active roles</span><span class="val" :class="{ muted: !activeRoles.length }">{{ activeRoles.length ? activeRoles.join(', ') : 'Employee only' }}</span></div>
              <div class="field"><span class="lbl">Signature</span><span class="val">{{ signatureSummary }}</span></div>
              <div class="field"><span class="lbl">Cooling period</span><span class="val">{{ user.coolingPeriodElapsed ? 'Over' : 'In progress' }}</span></div>
            </div>
          </v-card>
          <SignatureUpload :has-signature="user.hasSignature" :status="user.signatureStatus" :approved-at="user.signatureApprovedAt" :approved-by-name="user.signatureApprovedByName" :image-url="signatureUrl" :uploading="uploadingSignature" :removing="removingSignature" :disabled="isSelf" @upload="uploadSignature" @remove="removeSignatureDialog = true" />
        </aside>
      </div>

      <AppConfirmDialog
        v-model="activeDialog"
        :title="user.isActive ? 'Deactivate account' : 'Activate account'"
        :message="
          user.isActive
            ? `${user.fullName} will no longer be able to sign in. Their reports and approvals stay on record.`
            : `${user.fullName} will be able to sign in again.`
        "
        :confirm-text="user.isActive ? 'Deactivate' : 'Activate'"
        :confirm-color="user.isActive ? 'error' : 'success'"
        :loading="togglingActive"
        @confirm="toggleActive"
      />

      <AppConfirmDialog
        v-model="removeSignatureDialog"
        title="Remove signature"
        :message="`${user.fullName}'s signature will be deleted. Every R47 they prepared or approved, including past ones, will print their name without a signature until a new one is uploaded.`"
        confirm-text="Remove"
        confirm-color="error"
        :loading="removingSignature"
        @confirm="removeSignature"
      />

      <ResetPasswordDialog v-model="passwordOpen" :full-name="user.fullName" :saving="savingPassword" :errors="passwordErrors" @submit="resetPassword" />
    </template>

    <template v-if="compact && user && !isSelf && !editOpen" #bottom>
      <v-btn class="press" variant="outlined" prepend-icon="mdi-lock-reset" @click="passwordOpen = true">Reset password</v-btn>
      <v-btn class="press" :color="user.isActive ? 'error' : 'success'" variant="tonal" @click="activeDialog = true">
        {{ user.isActive ? 'Deactivate' : 'Activate' }}
      </v-btn>
    </template>
  </AuthenticatedLayout>
</template>

<style scoped>
.detail {
  display: flex;
  flex-direction: column;
  gap: 16px;
}
.detail--wide {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 320px;
  align-items: start;
}
.detail__main,
.detail__side {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-width: 0;
}
.profile {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px 24px;
  padding: 16px 20px;
}
.profile--stack {
  grid-template-columns: 1fr;
}
@media (max-width: 959.98px) {
  .profile {
    grid-template-columns: 1fr;
  }
}
</style>
