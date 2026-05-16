import { LucideIcon } from 'lucide-react';

interface MetricCardProps {
  title: string;
  value: number | string;
  icon: LucideIcon;
  bgColor?: string;
  iconColor?: string;
  suffix?: string;
  animationDelay?: number;
}

/**
 * Card reutilizável para exibir métricas do dashboard
 */
export function MetricCard({
  title,
  value,
  icon: Icon,
  bgColor = 'bg-primary-50',
  iconColor = 'text-primary-600',
  suffix = '',
  animationDelay = 0
}: MetricCardProps) {
  return (
    <div 
      className="metric-card bg-white rounded-xl border border-gray-200 p-4 xl:p-6 shadow-sm hover:shadow-md transition-all duration-300 animate-fade-in"
      style={{ animationDelay: `${animationDelay}ms` }}
    >
      <div className="flex items-center justify-between">
        <div className="flex-1">
          <p className="metric-card-title text-sm text-gray-500 font-medium mb-2">{title}</p>
          <p className="metric-card-value text-2xl xl:text-3xl font-bold text-gray-800">
            {value}
            {suffix && <span className="text-lg text-gray-500 ml-1">{suffix}</span>}
          </p>
        </div>
        <div className={`metric-card-icon w-12 h-12 xl:w-14 xl:h-14 ${bgColor} rounded-xl flex items-center justify-center flex-shrink-0`}>
          <Icon className={`w-6 h-6 xl:w-7 xl:h-7 ${iconColor}`} />
        </div>
      </div>
    </div>
  );
}
