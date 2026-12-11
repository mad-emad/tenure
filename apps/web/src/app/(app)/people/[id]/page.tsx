import { ProfilePraise } from "@/features/praise/components/profile-praise";
import type { Metadata } from "next";
import { ActivityProfileTab } from "@/features/activity/components/activity-profile-tab";
import { AssetsProfileTab } from "@/features/assets/components/assets-profile-tab";
import { AttendanceProfileTab } from "@/features/attendance/components/attendance-profile-tab";
import { CompensationProfileTab } from "@/features/compensation/components/compensation-profile-tab";
import { LoansProfileTab } from "@/features/compensation/components/loans-profile-tab";
import { DocumentsProfileTab } from "@/features/documents/components/documents-profile-tab";
import { ExpensesProfileTab } from "@/features/expenses/components/expenses-profile-tab";
import { LeaveProfileTab } from "@/features/leave/components/leave-profile-tab";
import { PersonDetailPage } from "@/features/people/components/person-detail-page";

export const metadata: Metadata = { title: "Profile" };

// Each other module's profile tab is placed here, as the signed-in layout places the shell's
// slots (D79, WEB-33), because a feature does not import another feature.
export default async function Page({ params }: PageProps<"/people/[id]">) {
  const { id } = await params;
  return (
    <PersonDetailPage
      id={id}
      moduleTabs={{
        attendance: <AttendanceProfileTab employeeId={id} />,
        leave: <LeaveProfileTab employeeId={id} />,
        compensation: <CompensationProfileTab employeeId={id} />,
        loans: <LoansProfileTab employeeId={id} />,
        expenses: <ExpensesProfileTab employeeId={id} />,
        documents: <DocumentsProfileTab employeeId={id} />,
        assets: <AssetsProfileTab employeeId={id} />,
        praise: <ProfilePraise employeeId={id} />,
        history: <ActivityProfileTab employeeId={id} />,
      }}
    />
  );
}
