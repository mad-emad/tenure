"use client";

import { UndoLeftIcon } from "@solar-icons/react/linear/undo-left";
import { useState } from "react";
import { ChartCard } from "@/components/shared/chart-card";
import { Comments } from "@/components/shared/comments";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DocumentDetails } from "@/components/shared/document-details";
import { FileList } from "@/components/shared/file-upload";
import { DateText, Duration, Money } from "@/components/shared/format";
import { OrgChart, OrgViewToggle, useOrgView } from "@/components/shared/org-chart";
import { PrintLayout } from "@/components/shared/print-layout";
import { StatCard } from "@/components/shared/stat-card";
import { Tabs } from "@/components/shared/url-tabs";
import { Button } from "@/components/ui/button";
import { routes } from "@/lib/routes";
import {
  type GalleryDepartment,
  galleryComments,
  galleryDepartments,
  galleryNames,
  galleryOrg,
  galleryPeople,
} from "./gallery-data";
import { GallerySection } from "./gallery-section";

const columns: DataTableColumn<GalleryDepartment>[] = [
  { id: "name", header: "Name", sortKey: "name", cell: (row) => row.name },
  { id: "head", header: "Head", cell: (row) => row.head, hideable: true },
  { id: "people", header: "People", sortKey: "people", align: "end", cell: (row) => row.people },
];

function Table() {
  const table = useTableState({ defaultSort: "name" });
  const query = {
    data: { items: galleryDepartments, total: 3, page: 1, pageSize: 25 },
    isPending: false,
    isError: false,
    error: null,
    refetch: () => undefined,
  };
  return (
    <DataTable
      columns={columns}
      query={query}
      table={table}
      searchLabel="Search departments"
      emptyState={{ title: "No departments yet." }}
      rowActions={(row) => [
        { label: "Edit", onSelect: () => undefined },
        { label: `Delete ${row.name}`, onSelect: () => undefined, destructive: true },
      ]}
    />
  );
}

function Figures() {
  return (
    <div className="grid gap-4 md:grid-cols-3">
      <StatCard
        caption="Paid this month"
        value={<Money amount={4250} />}
        trend="3 more than last month"
        link={{ href: routes.admin.expenses, label: "Expenses" }}
      />
      <StatCard caption="Worked today" value={<Duration minutes={450} />} />
      <StatCard
        caption="Leave balance"
        value={<Duration days={1.67} />}
        trend={<DateText value="2026-12-07T14:05:00Z" show="relative" />}
      />
      <div className="md:col-span-3">
        <ChartCard
          title="Requests this year"
          summary="Most requests were approved; four are waiting."
          chart={{
            kind: "bar",
            categoryKey: "month",
            data: [
              { month: "Oct", approved: 12, waiting: 2 },
              { month: "Nov", approved: 9, waiting: 1 },
              { month: "Dec", approved: 4, waiting: 4 },
            ],
            series: [
              { key: "approved", label: "Approved", color: "success" },
              { key: "waiting", label: "Waiting", color: "warning" },
            ],
          }}
        />
      </div>
    </div>
  );
}

function Threads() {
  const [tab, setTab] = useState("comments");
  return (
    <Tabs
      label="Record"
      value={tab}
      onValueChange={setTab}
      tabs={[
        { value: "comments", label: "Comments", count: 2 },
        { value: "document", label: "Document" },
      ]}
    >
      {tab === "comments" ? (
        <Comments
          comments={galleryComments}
          names={galleryNames}
          mentions={{ people: galleryPeople, onSearch: () => undefined }}
          canComment
          onAdd={async () => undefined}
          onEdit={async () => undefined}
          onDelete={async () => undefined}
          onLike={() => undefined}
        />
      ) : (
        <DocumentDetails
          title="Passport"
          status="verified"
          fields={[
            { label: "Passport number", value: "X1234567" },
            { label: "Issued by", value: "Ministry of Interior" },
          ]}
          expiresOn="2031-04-30"
          files={
            <FileList
              files={[
                {
                  id: "f1",
                  name: "passport-scan.pdf",
                  contentType: "application/pdf",
                  size: 348_160,
                },
              ]}
            />
          }
          history={[
            { id: "h1", label: "Uploaded", at: "2026-11-02T10:00:00Z", by: "Ana Lee" },
            { id: "h2", label: "Verified", at: "2026-11-03T09:00:00Z", by: "Mira Holt" },
          ]}
          actions={
            <Button variant="outline">
              <UndoLeftIcon aria-hidden />
              Withdraw
            </Button>
          }
        />
      )}
    </Tabs>
  );
}

function OrgSample() {
  const [view, setView] = useOrgView();
  return (
    <div className="flex flex-col gap-4">
      <OrgViewToggle view={view} onChange={setView} className="self-end" />
      <OrgChart roots={galleryOrg} organizationName="Northwind Studio" view={view} />
    </div>
  );
}

export function RecordsGallery() {
  return (
    <>
      <GallerySection title="Data table">
        <Table />
      </GallerySection>
      <GallerySection title="Figures and charts">
        <Figures />
      </GallerySection>
      <GallerySection title="Comments and documents">
        <Threads />
      </GallerySection>
      <GallerySection title="Org chart">
        <OrgSample />
      </GallerySection>
      <GallerySection title="Print layout">
        <PrintLayout title="Pay preview">
          <p className="text-sm">December 2026 · Ana Lee · Engineering lead</p>
          <p className="text-2xl font-semibold">
            <Money amount={5120.5} />
          </p>
        </PrintLayout>
      </GallerySection>
    </>
  );
}
